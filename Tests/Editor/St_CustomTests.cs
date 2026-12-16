using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class St_CustomTests
	{
		const string StateField = "_state";
		const string OldName = "\"CustomState\"";

		readonly Dictionary<State, string> names = new();

		GameObject owner;
		ParallelTestMachine machine;
		List<string> log;

		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(St_CustomTests));
			machine = new ParallelTestMachine(owner);
			log = new();
			names.Clear();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		#region Arity

		[Test]
		public void EnterRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			St_Custom last = new();
			state.onEnter = () => log.Add("none");
			state.onEnterWith = (other, self) => log.Add($"{Is(other, last, "other")} {Is(self, state, "self")}");

			state.OnEnter(last);

			CollectionAssert.AreEqual(new[] { "none", "other self" }, log);
		}

		[Test]
		public void ExitRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			St_Custom next = new();
			state.onExit = () => log.Add("none");
			state.onExitWith = (other, self) => log.Add($"{Is(other, next, "other")} {Is(self, state, "self")}");

			state.OnExit(next);

			CollectionAssert.AreEqual(new[] { "none", "other self" }, log);
		}

		[Test]
		public void UpdateRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			state.onUpdate = () => log.Add("none");
			state.onUpdateWith = self => log.Add(Is(self, state, "self"));

			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void PhysicsRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			state.onPhysics = () => log.Add("none");
			state.onPhysicsWith = self => log.Add(Is(self, state, "self"));

			state.OnPhysics();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void LateUpdateRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			state.onLateUpdate = () => log.Add("none");
			state.onLateUpdateWith = self => log.Add(Is(self, state, "self"));

			state.OnLateUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void GizmosRunsThePlainHookThenItsTwin()
		{
			St_Custom state = new();
			state.onGizmos = () => log.Add("none");
			state.onGizmosWith = self => log.Add(Is(self, state, "self"));

			state.OnGizmos();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		#endregion

		#region Assignment

		[Test]
		public void AssigningABareLambdaReplacesTheHook()
		{
			St_Custom state = new();
			state.onEnter = () => log.Add("replaced");
			state.onEnter = () => log.Add("enter");
			state.onUpdate = () => log.Add("update");

			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "enter", "update" }, log);
		}

		[Test]
		public void AddingAndRemovingStackCallbacks()
		{
			St_Custom state = new();
			Action second = () => log.Add("second");
			state.onUpdate += () => log.Add("first");
			state.onUpdate += second;
			state.onUpdate += () => log.Add("third");
			state.onUpdate -= second;

			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "first", "third" }, log);
		}

		[Test]
		public void MethodGroupsAssign()
		{
			St_Custom state = new()
			{
				onEnter = None,
				onEnterWith = Both,
				onUpdateWith = Self,
			};

			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "both", "self" }, log);
		}

		[Test]
		public void ObjectInitialisersTakeBareLambdas()
		{
			St_Custom state = new()
			{
				onEnter = () => log.Add("enter"),
				onUpdateWith = self => log.Add(self.GetType().Name),
			};

			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "enter", nameof(St_Custom) }, log);
		}

		#endregion

		#region Gaps

		[Test]
		public void EveryWayOfMakingOneStartsWithEmptyCallbacks()
		{
			StateReference saved = new();
			typeof(StateReference)
				.GetField(StateField, BindingFlags.Instance | BindingFlags.NonPublic)
				.SetValue(saved, new St_Custom());
			StateReference loaded = new();
			JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(saved), loaded);

			AssertDefaults(new St_Custom());
			AssertDefaults(JsonUtility.FromJson<St_Custom>(JsonUtility.ToJson(new St_Custom())));
			AssertDefaults((St_Custom)saved.Create());
			AssertDefaults((St_Custom)saved.Create());
			AssertDefaults((St_Custom)loaded.Create());
		}

		[Test]
		public void UnassignedCallbacksDoNothing()
		{
			St_Custom state = new();

			Assert.DoesNotThrow(() => RunEveryHook(state));
		}

		[Test]
		public void OnlySomeCallbacksSetRunsTheRestAsNothing()
		{
			St_Custom state = new();
			state.onUpdate = () => log.Add("update");
			state.onExitWith = (_, _) => log.Add("exit");

			RunEveryHook(state);

			CollectionAssert.AreEqual(new[] { "update", "exit" }, log);
		}

		[Test]
		public void ACallbackSetToNullDoesNothing()
		{
			St_Custom state = new();
			state.onEnter = () => log.Add("enter");
			state.onUpdate = () => log.Add("update");
			state.onEnter = null;

			RunEveryHook(state);

			CollectionAssert.AreEqual(new[] { "update" }, log);
		}

		[Test]
		public void ADeserialisedStateRunsWithNothingSet()
		{
			St_Custom state = new();
			St_Custom uninitialised = (St_Custom)FormatterServices.GetUninitializedObject(typeof(St_Custom));

			Assert.DoesNotThrow(() => RunEveryHook(JsonUtility.FromJson<St_Custom>(JsonUtility.ToJson(state))));
			Assert.DoesNotThrow(() => RunEveryHook(uninitialised));
		}

		[Test]
		public void EnterAndExitPassANullOtherState()
		{
			St_Custom state = new();
			state.onEnterWith = (other, self) => log.Add($"enter {other == null} {Is(self, state, "self")}");
			state.onExitWith = (other, self) => log.Add($"exit {other == null} {Is(self, state, "self")}");

			state.OnEnter(null);
			state.OnExit(null);

			CollectionAssert.AreEqual(new[] { "enter True self", "exit True self" }, log);
		}

		[Test]
		public void SerialisedDataNamingCustomStateStillLoads()
		{
			StateReference saved = new();
			typeof(StateReference)
				.GetField(StateField, BindingFlags.Instance | BindingFlags.NonPublic)
				.SetValue(saved, new St_Custom());

			string json = JsonUtility.ToJson(saved);
			StringAssert.Contains($"\"{nameof(St_Custom)}\"", json);

			StateReference loaded = new();
			JsonUtility.FromJsonOverwrite(json.Replace($"\"{nameof(St_Custom)}\"", OldName), loaded);

			Assert.AreEqual(typeof(St_Custom), loaded.StateType);
		}

		#endregion

		#region StateMachine

		[Test]
		public void AMachineDrivesEveryHook()
		{
			St_Custom first = Logged("a");
			St_Custom second = Logged("b");

			machine.SetState(first);
			machine.Inspect.Tick(0f);
			machine.Inspect.Physics();
			machine.Inspect.Late();
			machine.Inspect.Gizmos();
			machine.SetState(second);

			CollectionAssert.AreEqual(
				new[]
				{
					"a enter",
					"a enter from none",
					"a update",
					"a update self",
					"a physics",
					"a physics self",
					"a late",
					"a late self",
					"a gizmos",
					"a gizmos self",
					"a exit",
					"a exit to b",
					"b enter",
					"b enter from a",
				},
				log);
		}

		[Test]
		public void ParallelStatesEachGetThemselves()
		{
			St_Custom a = new();
			St_Custom b = new();
			a.onUpdateWith = self => log.Add($"a {Is(self, a, "self")}");
			b.onUpdateWith = self => log.Add($"b {Is(self, b, "self")}");

			machine.SetParallel(a, b);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a self", "b self" }, log);
		}

		[Test]
		public void AFinishedParallelStateExitsToNull()
		{
			St_Custom finishing = Quiet("b");
			finishing.onUpdateWith = self => self.stateMachine.Proceed();

			machine.SetParallel(Quiet("a"), finishing);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a enter from none", "b enter from none", "b exit to none" }, log);
		}

		[Test]
		public void AStateAddedBesideAnotherEntersFromNull()
		{
			machine.SetState(Quiet("a"));
			machine.AddParallel(Quiet("b"));

			CollectionAssert.AreEqual(new[] { "a enter from none", "b enter from none" }, log);
		}

		[Test]
		public void AMachineRunsBareLambdaAssignments()
		{
			St_Custom state = new();
			state.onEnter = () => log.Add("enter");
			state.onUpdate = () => machine.Proceed();
			state.onExit = () => log.Add("exit");

			machine.SetState(state);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "enter", "exit" }, log);
		}

		#endregion

		St_Custom Logged(string name)
		{
			List<string> entries = log;
			St_Custom state = Quiet(name);
			state.onEnter = () => entries.Add($"{name} enter");
			state.onUpdate = () => entries.Add($"{name} update");
			state.onUpdateWith = self => entries.Add($"{name} update {Is(self, state, "self")}");
			state.onPhysics = () => entries.Add($"{name} physics");
			state.onPhysicsWith = self => entries.Add($"{name} physics {Is(self, state, "self")}");
			state.onLateUpdate = () => entries.Add($"{name} late");
			state.onLateUpdateWith = self => entries.Add($"{name} late {Is(self, state, "self")}");
			state.onGizmos = () => entries.Add($"{name} gizmos");
			state.onGizmosWith = self => entries.Add($"{name} gizmos {Is(self, state, "self")}");
			state.onExit = () => entries.Add($"{name} exit");

			return state;
		}

		St_Custom Quiet(string name)
		{
			List<string> entries = log;
			Dictionary<State, string> known = names;

			St_Custom state = new()
			{
				onEnterWith = (other, _) => entries.Add($"{name} enter from {Label(other)}"),
				onExitWith = (other, _) => entries.Add($"{name} exit to {Label(other)}"),
			};

			known[state] = name;

			return state;

			string Label(State other) => other != null && known.TryGetValue(other, out string found) ? found : "none";
		}

		static void AssertDefaults(St_Custom state)
		{
			Delegate[] hooks =
			{
				state.onEnter, state.onEnterWith, state.onUpdate, state.onUpdateWith,
				state.onPhysics, state.onPhysicsWith, state.onLateUpdate, state.onLateUpdateWith,
				state.onGizmos, state.onGizmosWith, state.onExit, state.onExitWith,
			};

			CollectionAssert.AllItemsAreNotNull(hooks);
		}

		static void RunEveryHook(State state)
		{
			state.OnEnter(null);
			state.OnUpdate();
			state.OnPhysics();
			state.OnLateUpdate();
			state.OnGizmos();
			state.OnExit(null);
		}

		static string Is(
			State actual,
			State expected,
			string label)
				=> ReferenceEquals(actual, expected) ? label : "wrong";

		void None() => log.Add("none");

		void Self(State state) => log.Add("self");

		void Both(
			State other,
			State self)
				=> log.Add("both");
	};
};
