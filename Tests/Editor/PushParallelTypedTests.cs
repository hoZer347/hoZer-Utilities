using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class PushParallelTypedTests
	{
		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(PushParallelTypedTests));
			machine = new ParallelTestMachine(owner);
			log = new();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		#region Created

		[Test]
		public void CreatedStatesComeBackTypedAsOneGroup()
		{
			(St_Test_Record record, St_Test_Count count) = machine.PushParallel<St_Test_Record, St_Test_Count>();

			CollectionAssert.AreEqual(new State[] { record, count }, Group(0));
		}

		[Test]
		public void ThreeAndFourCreatedStatesComeBackInGroupOrder()
		{
			(St_Test_Count a, St_Test_Record b, St_Test_Count c) = machine.PushParallel<St_Test_Count, St_Test_Record, St_Test_Count>();
			(St_Test_Record d, St_Test_Count e, St_Test_Record f, St_Test_Count g) = machine.PushParallel<St_Test_Record, St_Test_Count, St_Test_Record, St_Test_Count>();

			CollectionAssert.AreEqual(new State[] { a, b, c }, Group(0));
			CollectionAssert.AreEqual(new State[] { d, e, f, g }, Group(1));
		}

		[Test]
		public void TheGroupQueuesLastLikePush()
		{
			St_Test_Record first = machine.Push(Record("first"));
			(St_Test_Count a, St_Test_Count b) = machine.PushParallel<St_Test_Count, St_Test_Count>();

			Assert.AreSame(first, machine.Inspect.Queued[0]);
			CollectionAssert.AreEqual(new State[] { a, b }, Group(1));
		}

		[Test]
		public void CreatedStatesAreSetUpBeforeTheyEnter()
		{
			(St_Test_Record a, St_Test_Record b) = machine.PushParallel<St_Test_Record, St_Test_Record>();

			Assert.AreEqual(0, a.Log.Count + b.Log.Count);

			Setup(a, "a");
			Setup(b, "b");
			machine.Proceed();

			CollectionAssert.AreEqual(new[] { "a enter", "b enter" }, log);
		}

		[Test]
		public void CreatedStatesRunInParallel()
		{
			(St_Test_Record record, St_Test_Count count) = machine.PushParallel<St_Test_Record, St_Test_Count>();
			Setup(record, "a");

			machine.Proceed();
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a enter", "a update", "a update" }, log);
			Assert.AreEqual(1, count.Entered);
			Assert.AreEqual(2, count.Updated);
			Assert.AreSame(machine, record.stateMachine);
			Assert.AreSame(owner, count.gameObject);
		}

		[Test]
		public void TheGroupProceedsOnceEveryStateHas()
		{
			(St_Test_Record a, St_Test_Record b) = machine.PushParallel<St_Test_Record, St_Test_Record>();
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

		#endregion

		#region Passed

		[Test]
		public void PassedStatesComeBackAsTheSameInstancesAfterTheCreatedOnes()
		{
			St_Test_Record passed = Record("p");

			(St_Test_Count made, State same) = machine.PushParallel<St_Test_Count>(passed);

			Assert.AreSame(passed, same);
			CollectionAssert.AreEqual(new State[] { made, passed }, Group(0));
		}

		[Test]
		public void EveryMixOfCreatedAndPassedKeepsItsOrder()
		{
			St_Test_Record p = Record("p");
			St_Test_Record q = Record("q");
			St_Test_Record r = Record("r");

			(St_Test_Count a, State a1, State a2) = machine.PushParallel<St_Test_Count>(p, q);
			(St_Test_Count b, State b1, State b2, State b3) = machine.PushParallel<St_Test_Count>(p, q, r);
			(St_Test_Count c, St_Test_Record d, State c1) = machine.PushParallel<St_Test_Count, St_Test_Record>(p);
			(St_Test_Count e, St_Test_Record f, State e1, State e2) = machine.PushParallel<St_Test_Count, St_Test_Record>(p, q);
			(St_Test_Count g, St_Test_Record h, St_Test_Count i, State g1) = machine.PushParallel<St_Test_Count, St_Test_Record, St_Test_Count>(p);

			CollectionAssert.AreEqual(new State[] { a, p, q }, Group(0));
			CollectionAssert.AreEqual(new State[] { b, p, q, r }, Group(1));
			CollectionAssert.AreEqual(new State[] { c, d, p }, Group(2));
			CollectionAssert.AreEqual(new State[] { e, f, p, q }, Group(3));
			CollectionAssert.AreEqual(new State[] { g, h, i, p }, Group(4));
			CollectionAssert.AreEqual(new State[] { p, q }, new[] { a1, a2 });
			CollectionAssert.AreEqual(new State[] { p, q, r }, new[] { b1, b2, b3 });
			CollectionAssert.AreEqual(new State[] { p, p, q, p }, new[] { c1, e1, e2, g1 });
		}

		[Test]
		public void APassedStateKeepsItsCallbacksAndRunsBesideTheCreatedOne()
		{
			St_Test_Record passed = Record("p");
			int calls = 0;
			passed.Updating = _ => calls++;

			(St_Test_Count made, _) = machine.PushParallel<St_Test_Count>(passed);
			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreEqual(1, calls);
			Assert.AreEqual(1, made.Updated);
			CollectionAssert.AreEqual(new[] { "p enter", "p update" }, log);
		}

		[Test]
		public void AStatePushesATypedGroupThroughItsOwnBinding()
		{
			St_Test_Record passed = Record("p");
			St_Test_PushTyped pusher = new() { Passed = passed };

			machine.SetState(pusher);
			machine.Inspect.Tick(0f);

			Assert.AreSame(passed, pusher.Pushed.Passed);
			CollectionAssert.AreEqual(new State[] { pusher.Pushed.Made, passed }, Group(0));
		}

		#endregion

		#region Private Functionality

		IReadOnlyList<State> Group(int index) => StateMachineCore.SubStatesOf(machine.Inspect.Queued[index]);

		St_Test_Record Record(string name) => new() { Name = name, Log = log };

		void Setup(
			St_Test_Record record,
			string name)
		{
			record.Name = name;
			record.Log = log;
		}

		GameObject owner;
		ParallelTestMachine machine;
		List<string> log;

		#endregion
	};
};
