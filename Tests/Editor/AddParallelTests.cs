using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class AddParallelTests
	{
		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(AddParallelTests));
			machine = new ParallelTestMachine(owner);
			log = new();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		[Test]
		public void AddingBesideAStateKeepsItRunning()
		{
			machine.SetState(Record("a"));
			machine.AddParallel(Record("b"));
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a enter", "b enter", "a update", "b update" }, log);
		}

		[Test]
		public void AddingToAParallelGroupJoinsIt()
		{
			machine.SetParallel(Record("a"), Record("b"));
			machine.AddParallel(Record("c"));
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(
				new[] { "a enter", "b enter", "c enter", "a update", "b update", "c update" },
				log);
		}

		[Test]
		public void AnAddedStateThatProceedsLeavesTheOthers()
		{
			St_Test_Record added = Record("b");
			added.Updating = static state => state.stateMachine.Proceed();

			machine.SetState(Record("a"));
			machine.AddParallel(added);
			machine.Inspect.Tick(0f);
			log.Clear();
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a update" }, log);
		}

		[Test]
		public void AStateThatAddsThenProceedsLeavesOnlyItself()
		{
			St_Test_Record first = Record("a");
			St_Test_Record added = Record("b");
			first.Updating = state =>
			{
				state.stateMachine.AddParallel(added);
				state.stateMachine.Proceed();
			};

			machine.SetState(first);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a enter", "a update", "b enter", "a exit", "b update" }, log);
		}

		[Test]
		public void ASubStateThatAddsThenProceedsLeavesOnlyItself()
		{
			St_Test_Record first = Record("a");
			St_Test_Record added = Record("c");
			first.Updating = state =>
			{
				state.stateMachine.AddParallel(added);
				state.stateMachine.Proceed();
			};

			machine.SetParallel(first, Record("b"));
			machine.Inspect.Tick(0f);
			log.Clear();
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "b update", "c update" }, log);
		}

		[Test]
		public void AddingWithNothingRunningStartsIt()
		{
			St_Test_Record added = Record("a");

			machine.AddParallel(added);
			machine.Inspect.Tick(0f);

			Assert.AreSame(added, machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter", "a update" }, log);
		}

		[Test]
		public void AddingWhileDisabledRunsOnceEnabled()
		{
			machine.SetState(Record("a"));
			machine.Disable();
			machine.AddParallel(Record("b"));
			machine.Inspect.Tick(0f);
			machine.Enable();
			machine.Inspect.Tick(0f);

			CollectionAssert.AreEqual(new[] { "a enter", "b enter", "a update", "b update" }, log);
		}

		[Test]
		public void AddingWhileDisabledWithNothingRunningStartsOnceEnabled()
		{
			St_Test_Record added = Record("a");

			machine.Disable();
			machine.AddParallel(added);
			machine.Inspect.Tick(0f);
			machine.Enable();
			machine.Inspect.Tick(0f);

			Assert.AreSame(added, machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter", "a update" }, log);
		}

		[Test]
		public void AnAddedStateIsBoundToTheMachine()
		{
			machine.SetState(Record("a"));

			St_Test_Record added = machine.AddParallel(Record("b"));

			Assert.AreSame(machine, added.stateMachine);
			Assert.AreSame(owner, added.gameObject);
		}

		#region Private Functionality

		St_Test_Record Record(string name) => new() { Name = name, Log = log };

		GameObject owner;
		ParallelTestMachine machine;
		List<string> log;

		#endregion
	};
};
