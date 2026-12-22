using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class PushTests
	{
		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(PushTests));
			machine = new ParallelTestMachine(owner);
			log = new();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		#region Call Sites

		[Test]
		public void CreatedStatesComeBackTypedAsOneGroup()
		{
			(St_Test_Count first, St_Test_Record second) = machine.Push<St_Test_Count, St_Test_Record>();

			Assert.AreEqual(1, machine.Inspect.Queued.Count);
			CollectionAssert.AreEqual(new State[] { first, second }, Group(0));
		}

		[Test]
		public void PassedStatesComeBackTypedAsPassedAfterTheCreatedOnes()
		{
			St_Test_Record x = Record("x");
			St_Test_Count y = new();

			(St_Test_Count a, St_Test_Count b, St_Test_Record passedX, St_Test_Count passedY) = machine.Push<St_Test_Count, St_Test_Count, St_Test_Record, St_Test_Count>(x, y);

			Assert.AreSame(x, passedX);
			Assert.AreSame(y, passedY);
			Assert.AreEqual(1, machine.Inspect.Queued.Count);
			CollectionAssert.AreEqual(new State[] { a, b, x, y }, Group(0));
		}

		[Test]
		public void OnlyPassedStatesInferTheirTypes()
		{
			St_Test_Record x = Record("x");
			St_Test_Count y = new();
			St_Test_Record z = Record("z");

			(St_Test_Record passedX, St_Test_Count passedY, St_Test_Record passedZ) = machine.Push(x, y, z);

			CollectionAssert.AreEqual(new State[] { x, y, z }, new State[] { passedX, passedY, passedZ });
			CollectionAssert.AreEqual(new State[] { x, y, z }, Group(0));
		}

		[Test]
		public void EightStatesGoInOneGroup()
		{
			St_Test_Record x = Record("x");
			St_Test_Record y = Record("y");

			(St_Test_Count a, St_Test_Count b, St_Test_Count c, St_Test_Count d, St_Test_Count e, St_Test_Count f, St_Test_Record passedX, St_Test_Record passedY) =
				machine.Push<St_Test_Count, St_Test_Count, St_Test_Count, St_Test_Count, St_Test_Count, St_Test_Count, St_Test_Record, St_Test_Record>(x, y);

			Assert.AreEqual(1, machine.Inspect.Queued.Count);
			CollectionAssert.AreEqual(new State[] { a, b, c, d, e, f, passedX, passedY }, Group(0));
			CollectionAssert.AreEqual(new State[] { x, y }, new State[] { passedX, passedY });
		}

		[Test]
		public void TheGroupQueuesLastAndRunsInParallel()
		{
			machine.Push(Record("first"));
			St_Test_Record passed = Record("p");

			(St_Test_Count made, St_Test_Record same) = machine.Push<St_Test_Count, St_Test_Record>(passed);
			machine.Proceed();
			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreSame(passed, same);
			Assert.AreEqual(1, made.Entered);
			Assert.AreEqual(1, made.Updated);
			Assert.AreSame(machine, made.stateMachine);
			CollectionAssert.AreEqual(new[] { "first enter", "first exit", "p enter", "p update" }, log);
		}

		[Test]
		public void AStatePushesTheFamilyThroughItsOwnBinding()
		{
			St_Test_Record passed = Record("p");
			St_Test_PushFamily pusher = new() { Passed = passed };

			machine.SetState(pusher);
			machine.Inspect.Tick(0f);

			Assert.AreSame(passed, pusher.Pushed.Passed);
			CollectionAssert.AreEqual(new State[] { pusher.Pushed.Made, pusher.Pushed.Second, passed }, Group(0));
		}

		[Test]
		public void CreatedStatesAreSetUpBeforeTheyEnter()
		{
			(St_Test_Record a, St_Test_Record b) = machine.Push<St_Test_Record, St_Test_Record>();

			Assert.AreEqual(0, a.Log.Count + b.Log.Count);

			Setup(a, "a");
			Setup(b, "b");
			machine.Proceed();

			CollectionAssert.AreEqual(new[] { "a enter", "b enter" }, log);
		}

		[Test]
		public void TheGroupProceedsOnceEveryStateHas()
		{
			(St_Test_Record a, St_Test_Record b) = machine.Push<St_Test_Record, St_Test_Record>();
			St_Test_Record next = machine.Push(Record("next"));
			Setup(a, "a");
			Setup(b, "b");
			a.Updating = static state => state.stateMachine.Proceed();

			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreNotSame(next, machine.Current);

			b.Updating = static state => state.stateMachine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreSame(next, machine.Current);
			CollectionAssert.AreEqual(
				new[] { "a enter", "b enter", "a update", "a exit", "b update", "b update", "b exit", "next enter" },
				log);
		}

		[Test]
		public void APassedStateKeepsItsCallbacksAndRunsBesideTheCreatedOne()
		{
			St_Test_Record passed = Record("p");
			int calls = 0;
			passed.Updating = _ => calls++;

			(St_Test_Count made, _) = machine.Push<St_Test_Count, St_Test_Record>(passed);
			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreEqual(1, calls);
			Assert.AreEqual(1, made.Updated);
			CollectionAssert.AreEqual(new[] { "p enter", "p update" }, log);
		}

		[Test]
		public void PushFirstQueuesTheGroupNext()
		{
			St_Test_Record first = machine.Push(Record("first"));

			(St_Test_Count made, St_Test_Record passed) = machine.PushFirst<St_Test_Count, St_Test_Record>(Record("p"));

			CollectionAssert.AreEqual(new State[] { made, passed }, Group(0));
			Assert.AreSame(first, machine.Inspect.Queued[1]);
		}

		[Test]
		public void SetStateRunsTheGroupAtOnce()
		{
			machine.Push(Record("queued"));

			(St_Test_Count made, St_Test_Record passed) = machine.SetState<St_Test_Count, St_Test_Record>(Record("p"));

			CollectionAssert.AreEqual(new State[] { made, passed }, StateMachineCore.SubStatesOf(machine.Current));
			Assert.AreEqual(1, made.Entered);
			CollectionAssert.AreEqual(new[] { "p enter" }, log);
		}

		[Test]
		public void AMachineWithoutACoreRefusesGroups()
			=> Assert.Throws<NotSupportedException>(() => new CorelessMachine().Push<St_Test_Count, St_Test_Count>());

		#endregion

		#region Every Overload

		[TestCaseSource(nameof(Families))]
		public void EveryMixOfTwoToEightStatesHasAnOverload(string family)
		{
			List<(int Created, int Passed)> shapes = Overloads(typeof(GroupExtensions), family).Select(Shape).ToList();

			foreach (int total in Enumerable.Range(MinimumStates, MaximumStates - MinimumStates + 1))
				foreach (int passed in Enumerable.Range(0, total + 1))
					Assert.AreEqual(1, shapes.Count(shape => shape == (total - passed, passed)), $"{total - passed} created, {passed} passed");

			Assert.AreEqual(OverloadCount, shapes.Count);
		}

		[TestCaseSource(nameof(Families))]
		public void EveryOverloadRunsOneGroupOfItsStatesInOrder(string family)
		{
			int index = 0;

			foreach (MethodInfo overload in Overloads(typeof(GroupExtensions), family))
			{
				(int created, int passedCount) = Shape(overload);
				State[] passed = Enumerable.Range(0, passedCount).Select(i => (State)Record($"p{i}")).ToArray();
				Type[] types = Enumerable.Repeat(typeof(St_Test_Count), created).Concat(Enumerable.Repeat(typeof(St_Test_Record), passedCount)).ToArray();

				object tuple = overload.MakeGenericMethod(types).Invoke(null, new object[] { machine }.Concat(passed).ToArray());
				State[] returned = Items(tuple).ToArray();

				Assert.AreEqual(created + passedCount, returned.Length, overload.ToString());
				Assert.IsTrue(returned.Take(created).All(state => state is St_Test_Count), overload.ToString());
				CollectionAssert.AreEqual(passed, returned.Skip(created), overload.ToString());
				CollectionAssert.AreEqual(returned, GroupOf(family, index), overload.ToString());
				index++;
			}

			Assert.AreEqual(family == SetStateFamily ? 0 : index, machine.Inspect.Queued.Count);
		}

		[TestCaseSource(nameof(Families))]
		public void EveryOverloadHasAStateBindingAndAStaticTwin(string family)
		{
			MethodInfo[] bindings = Overloads(typeof(State), family, BindingFlags.Instance | BindingFlags.NonPublic).ToArray();
			MethodInfo[] statics = Overloads(typeof(StaticStateMachine), family).ToArray();

			foreach (MethodInfo overload in Overloads(typeof(GroupExtensions), family))
			{
				Assert.AreEqual(1, bindings.Count(binding => Shape(binding) == Shape(overload)), overload.ToString());
				Assert.AreEqual(1, statics.Count(twin => Shape(twin) == Shape(overload)), overload.ToString());
			}
		}

		#endregion

		#region Private Functionality

		IReadOnlyList<State> Group(int index) => StateMachineCore.SubStatesOf(machine.Inspect.Queued[index]);

		IReadOnlyList<State> GroupOf(
			string family,
			int index)
			=> family switch
			{
				SetStateFamily => StateMachineCore.SubStatesOf(machine.Current),
				PushFirstFamily => Group(0),
				_ => Group(index),
			};

		St_Test_Record Record(string name) => new() { Name = name, Log = log };

		void Setup(
			St_Test_Record record,
			string name)
		{
			record.Name = name;
			record.Log = log;
		}

		static IEnumerable<MethodInfo> Overloads(
			Type type,
			string family,
			BindingFlags flags = BindingFlags.Static | BindingFlags.Public)
			=> type.GetMethods(flags | BindingFlags.DeclaredOnly)
				.Where(method => method.Name == family && method.GetGenericArguments().Length >= MinimumStates);

		static (int Created, int Passed) Shape(MethodInfo overload)
		{
			int passed = overload.GetParameters().Count(static parameter => parameter.ParameterType.IsGenericParameter);
			return (overload.GetGenericArguments().Length - passed, passed);
		}

		static IEnumerable<State> Items(object tuple)
		{
			ITuple items = (ITuple)tuple;
			for (int item = 0; item < items.Length; item++)
				yield return (State)items[item];
		}

		const int MinimumStates = 2;

		const int MaximumStates = 8;

		const int OverloadCount = 42;

		const string SetStateFamily = nameof(GroupExtensions.SetState);

		const string PushFamily = nameof(GroupExtensions.Push);

		const string PushFirstFamily = nameof(GroupExtensions.PushFirst);

		static readonly string[] Families = { SetStateFamily, PushFamily, PushFirstFamily };

		GameObject owner;
		ParallelTestMachine machine;
		List<string> log;

		#endregion

		sealed class CorelessMachine : IStateMachine
		{
			public GameObject gameObject => null;
			public State Current => null;
			public _State SetState<_State>() where _State : State, new() => throw new NotImplementedException();
			public _State SetState<_State>(_State state) where _State : State => throw new NotImplementedException();
			public _State Push<_State>() where _State : State, new() => throw new NotImplementedException();
			public _State Push<_State>(_State state) where _State : State => throw new NotImplementedException();
			public _State PushFirst<_State>() where _State : State, new() => throw new NotImplementedException();
			public _State PushFirst<_State>(_State state) where _State : State => throw new NotImplementedException();
			public _State AddParallel<_State>() where _State : State, new() => throw new NotImplementedException();
			public _State AddParallel<_State>(_State state) where _State : State => throw new NotImplementedException();
			public State Proceed() => throw new NotImplementedException();
			public void Clear() => throw new NotImplementedException();
			public void Disable() => throw new NotImplementedException();
			public void Enable() => throw new NotImplementedException();
			public string FlushStateHistory() => throw new NotImplementedException();
			public StateMachineCore Inspect => null;
		};
	};
};
