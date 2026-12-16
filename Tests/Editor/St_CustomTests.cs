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
		public void EnterTakesEveryArity()
		{
			St_Custom state = new();
			St_Custom last = new();
			state.onEnter += () => log.Add("none");
			state.onEnter += self => log.Add(Is(self, state, "self"));
			state.onEnter += (other, self) => log.Add($"{Is(other, last, "other")} {Is(self, state, "self")}");

			state.OnEnter(last);

			CollectionAssert.AreEqual(new[] { "none", "self", "other self" }, log);
		}

		[Test]
		public void ExitTakesEveryArity()
		{
			St_Custom state = new();
			St_Custom next = new();
			state.onExit += () => log.Add("none");
			state.onExit += self => log.Add(Is(self, state, "self"));
			state.onExit += (other, self) => log.Add($"{Is(other, next, "other")} {Is(self, state, "self")}");

			state.OnExit(next);

			CollectionAssert.AreEqual(new[] { "none", "self", "other self" }, log);
		}

		[Test]
		public void UpdateTakesEveryArity()
		{
			St_Custom state = new();
			state.onUpdate += () => log.Add("none");
			state.onUpdate += self => log.Add(Is(self, state, "self"));

			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void PhysicsTakesEveryArity()
		{
			St_Custom state = new();
			state.onPhysics += () => log.Add("none");
			state.onPhysics += self => log.Add(Is(self, state, "self"));

			state.OnPhysics();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void LateUpdateTakesEveryArity()
		{
			St_Custom state = new();
			state.onLateUpdate += () => log.Add("none");
			state.onLateUpdate += self => log.Add(Is(self, state, "self"));

			state.OnLateUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		[Test]
		public void GizmosTakesEveryArity()
		{
			St_Custom state = new();
			state.onGizmos += () => log.Add("none");
			state.onGizmos += self => log.Add(Is(self, state, "self"));

			state.OnGizmos();

			CollectionAssert.AreEqual(new[] { "none", "self" }, log);
		}

		#endregion

		#region Assignment

		[Test]
		public void AssigningADelegateReplacesTheCallbacks()
		{
			St_Custom state = new();
			Action none = () => log.Add("none");
			Action<State> self = _ => log.Add("self");
			Action<State, State> both = (_, _) => log.Add("both");

			state.onEnter += () => log.Add("replaced");
			state.onEnter = none;
			state.OnEnter(null);
			state.onEnter = self;
			state.OnEnter(null);
			state.onEnter = both;
			state.OnEnter(null);
			state.onUpdate = none;
			state.OnUpdate();
			state.onUpdate = self;
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self", "both", "none", "self" }, log);
		}

		[Test]
		public void AssigningNullClearsTheCallbacks()
		{
			St_Custom state = new();
			state.onEnter += () => log.Add("enter");
			state.onUpdate += () => log.Add("update");

			state.onEnter = null;
			state.onUpdate = null;
			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.IsEmpty(log);
			Assert.IsTrue(state.onEnter.IsEmpty);
		}

		[Test]
		public void MethodGroupsOfEveryArityAdd()
		{
			St_Custom state = new();
			state.onEnter += None;
			state.onEnter += Self;
			state.onEnter += Both;
			state.onUpdate += None;
			state.onUpdate += Self;

			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self", "both", "none", "self" }, log);
		}

		[Test]
		public void ObjectInitialisersTakeBareLambdasOfEveryArity()
		{
			St_Custom state = new()
			{
				onEnter = { () => log.Add("none"), self => log.Add("self"), (other, self) => log.Add("both") },
				onUpdate = { () => log.Add("none"), self => log.Add("self") },
			};

			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "none", "self", "both", "none", "self" }, log);
		}

		[Test]
		public void ObjectInitialisersTakeDelegateValues()
		{
			Action<State, State> both = (_, _) => log.Add("both");
			Action<State> self = _ => log.Add("self");

			St_Custom state = new() { onEnter = both, onUpdate = self };
			state.OnEnter(null);
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "both", "self" }, log);
		}

		[Test]
		public void RemovingADelegateTakesOnlyThatOne()
		{
			St_Custom state = new();
			Action<State> kept = _ => log.Add("kept");
			Action<State> removed = _ => log.Add("removed");

			state.onUpdate += kept;
			state.onUpdate += removed;
			state.onUpdate -= removed;
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "kept" }, log);
		}

		[Test]
		public void RemovingAMulticastDelegateTakesItsRun()
		{
			St_Custom state = new();
			Action a = () => log.Add("a");
			Action b = () => log.Add("b");
			Action pair = a + b;

			state.onEnter += a;
			state.onEnter += pair;
			state.onEnter -= pair;
			state.OnEnter(null);

			CollectionAssert.AreEqual(new[] { "a" }, log);
		}

		[Test]
		public void ReadingAsADelegateSnapshotsTheCallbacks()
		{
			St_Custom state = new();
			state.onEnter += self => log.Add(Is(self, state, "self"));
			state.onUpdate += () => log.Add("update");

			Action<State, State> enter = state.onEnter;
			Action<State> update = state.onUpdate;
			state.onEnter += () => log.Add("later");
			enter(null, state);
			update(state);

			CollectionAssert.AreEqual(new[] { "self", "update" }, log);
		}

		[Test]
		public void AnEmptyHookReadsAsNull()
		{
			St_Custom state = new();

			Action<State, State> enter = state.onEnter;
			Action<State> update = state.onUpdate;

			Assert.IsNull(enter);
			Assert.IsNull(update);
		}

		[Test]
		public void ACallbackRemovingItselfStillLetsTheRestRun()
		{
			St_Custom state = new();
			Action<State> once = null;
			once = self => ((St_Custom)self).onUpdate -= once;

			state.onUpdate += once;
			state.onUpdate += () => log.Add("after");
			state.OnUpdate();
			state.OnUpdate();

			CollectionAssert.AreEqual(new[] { "after", "after" }, log);
		}

		#endregion

		#region Gaps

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
			state.onUpdate += () => log.Add("update");

			RunEveryHook(state);

			CollectionAssert.AreEqual(new[] { "update" }, log);
		}

		[Test]
		public void ACallbackSetToNullDoesNothing()
		{
			St_Custom state = new()
			{
				onEnter = null,
				onUpdate = null,
				onPhysics = null,
				onLateUpdate = null,
				onGizmos = null,
				onExit = null,
			};

			Assert.DoesNotThrow(() => RunEveryHook(state));
		}

		[Test]
		public void ADeserialisedStateRunsWithNothingSet()
		{
			St_Custom state = new();
			JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(state), state);
			St_Custom uninitialised = (St_Custom)FormatterServices.GetUninitializedObject(typeof(St_Custom));

			Assert.DoesNotThrow(() => RunEveryHook(JsonUtility.FromJson<St_Custom>(JsonUtility.ToJson(state))));
			Assert.DoesNotThrow(() => RunEveryHook(uninitialised));
			Assert.IsTrue(uninitialised.onEnter.IsEmpty);
		}

		[Test]
		public void EnterAndExitPassANullOtherState()
		{
			St_Custom state = new();
			state.onEnter += (other, self) => log.Add($"enter {other == null} {Is(self, state, "self")}");
			state.onExit += (other, self) => log.Add($"exit {other == null} {Is(self, state, "self")}");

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
					"a enter from none",
					"a update",
					"a physics",
					"a late",
					"a gizmos",
					"a exit to b",
					"b enter from a",
				},
				log);
		}

		[Test]
		public void ParallelStatesEachGetThemselves()
		{
			machine.SetParallel(Logged("a"), Logged("b"));
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(
				new[] { "a enter from none", "b enter from none", "a update", "b update" },
				log);
		}

		[Test]
		public void AFinishedParallelStateExitsToNull()
		{
			St_Custom finishing = Logged("b");
			finishing.onUpdate += self => self.stateMachine.Proceed();

			machine.SetParallel(Logged("a"), finishing);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(
				new[] { "a enter from none", "b enter from none", "a update", "b update", "b exit to none", "a update" },
				log);
		}

		[Test]
		public void AStateAddedBesideAnotherEntersFromNull()
		{
			machine.SetState(Logged("a"));
			machine.AddParallel(Logged("b"));

			CollectionAssert.AreEqual(new[] { "a enter from none", "b enter from none" }, log);
		}

		#endregion

		St_Custom Logged(string name)
		{
			List<string> entries = log;
			Dictionary<State, string> known = names;

			St_Custom state = new()
			{
				onEnter = { (other, self) => entries.Add($"{name} enter from {Label(other)}") },
				onUpdate = { () => entries.Add($"{name} update") },
				onPhysics = { () => entries.Add($"{name} physics") },
				onLateUpdate = { () => entries.Add($"{name} late") },
				onGizmos = { () => entries.Add($"{name} gizmos") },
				onExit = { (other, self) => entries.Add($"{name} exit to {Label(other)}") },
			};

			known[state] = name;

			return state;

			string Label(State other) => other != null && known.TryGetValue(other, out string found) ? found : "none";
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
