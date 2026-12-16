using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class ProceedToNoStateTests
	{
		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(ProceedToNoStateTests));
			machine = new ParallelTestMachine(owner);
			log = new();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		[Test]
		public void ProceedingPastTheLastStateExitsItOnceAndLeavesNoState()
		{
			St_Custom last = Logged("a", updating: () => machine.Proceed());

			machine.SetState(last);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);
			machine.Proceed();

			Assert.IsNull(machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a update", "a exit to none" }, log);
		}

		[Test]
		public void ProceedingWithNoStateAndNothingQueuedDoesNothing()
		{
			Assert.IsNull(machine.Proceed());
			machine.Inspect.Tick(0f);

			Assert.IsNull(machine.Current);
			CollectionAssert.IsEmpty(log);
		}

		[Test]
		public void AStatePushedAfterLeavingToNoStateEntersFromNone()
		{
			St_Custom next = Logged("b");

			machine.SetState(Logged("a"));
			machine.Proceed();
			machine.Push(next);
			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.AreSame(next, machine.Current);
			CollectionAssert.AreEqual(
				new[] { "a enter from none", "a exit to none", "b enter from none", "b update" },
				log);
		}

		[Test]
		public void AStatePushedFromOnExitIsEnteredInsteadOfNoState()
		{
			St_Custom pushed = Logged("b");
			St_Custom first = Logged("a", exiting: () => machine.Push(pushed));

			machine.SetState(first);
			machine.Proceed();

			Assert.AreSame(pushed, machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to none", "b enter from a" }, log);
		}

		[Test]
		public void ProceedingFromOnExitWithNothingQueuedExitsOnce()
		{
			St_Custom first = Logged("a", exiting: () => machine.Proceed());

			machine.SetState(first);
			machine.Proceed();
			machine.Inspect.Tick(0f);

			Assert.IsNull(machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to none" }, log);
		}

		[Test]
		public void ProceedingFromOnExitEntersTheNextStateOnce()
		{
			St_Custom first = Logged("a", exiting: () => machine.Proceed());
			St_Custom next = Logged("b");

			machine.SetState(first);
			machine.Push(next);
			machine.Proceed();

			Assert.AreSame(next, machine.Current);
			CollectionAssert.IsEmpty(machine.Inspect.Queued);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to b", "b enter from a" }, log);
		}

		[Test]
		public void SettingAStateFromOnExitGoesToIt()
		{
			St_Custom set = Logged("c");
			St_Custom queued = Logged("b");
			St_Custom first = Logged("a", exiting: () => machine.SetState(set));

			machine.SetState(first);
			machine.Push(queued);
			machine.Proceed();

			Assert.AreSame(set, machine.Current);
			CollectionAssert.AreEqual(new[] { queued }, machine.Inspect.Queued);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to b", "c enter from a" }, log);
		}

		[Test]
		public void AStatePushedFirstFromOnEnterRunsNext()
		{
			St_Custom pushed = Logged("c");
			St_Custom queued = Logged("b");
			St_Custom first = Logged("a", entering: () => machine.PushFirst(pushed));

			machine.Push(first);
			machine.Push(queued);
			machine.Proceed();

			Assert.AreSame(first, machine.Current);
			CollectionAssert.AreEqual(new[] { pushed, queued }, machine.Inspect.Queued);
		}

		[Test]
		public void ProceedingFromOnEnterMovesOnOnce()
		{
			bool proceeded = false;
			St_Custom skipped = Logged("a", entering: () =>
			{
				if (proceeded)
					return;

				proceeded = true;
				machine.Proceed();
			});
			St_Custom next = Logged("b");

			machine.Push(skipped);
			machine.Push(next);
			machine.Proceed();

			Assert.AreSame(next, machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to b", "b enter from a" }, log);
		}

		[Test]
		public void AParallelGroupWhoseStatesAllProceedLeavesNoState()
		{
			St_Custom left = Logged("a", updating: () => machine.Proceed());
			St_Custom right = Logged("b", updating: () => machine.Proceed());

			machine.SetParallel(left, right);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			Assert.IsNull(machine.Current);
			CollectionAssert.AreEqual(
				new[] { "a enter from none", "b enter from none", "a update", "a exit to none", "b update", "b exit to none" },
				log);
		}

		[Test]
		public void ASubStateProceedingFromItsOnExitLeavesTheOthersRunning()
		{
			St_Custom left = Logged("a", updating: () => machine.Proceed(), exiting: () => machine.Proceed());
			St_Custom right = Logged("b");

			machine.SetParallel(left, right);
			machine.Inspect.Tick(0f);
			machine.Inspect.Tick(0f);

			Assert.IsNotNull(machine.Current);
			CollectionAssert.AreEqual(
				new[] { "a enter from none", "b enter from none", "a update", "a exit to none", "b update", "b update" },
				log);
		}

		[Test]
		public void LeavingToNoStateIsNotDisabled()
		{
			machine.SetState(Logged("a"));
			machine.Proceed();
			machine.Disable();
			machine.Enable();
			machine.Inspect.Tick(0f);

			Assert.IsFalse(machine.Inspect.IsDisabled);
			Assert.IsNull(machine.Current);
			CollectionAssert.AreEqual(new[] { "a enter from none", "a exit to none" }, log);
		}

		St_Custom Logged(
			string name,
			System.Action entering = null,
			System.Action updating = null,
			System.Action exiting = null)
		{
			St_Custom state = new();
			state.onEnterWith = (lastState, self) =>
			{
				log.Add($"{name} enter from {NameOf(lastState)}");
				entering?.Invoke();
			};
			state.onUpdateWith = self =>
			{
				log.Add($"{name} update");
				updating?.Invoke();
			};
			state.onExitWith = (nextState, self) =>
			{
				log.Add($"{name} exit to {NameOf(nextState)}");
				exiting?.Invoke();
			};
			names[state] = name;

			return state;
		}

		string NameOf(State state) => state != null && names.TryGetValue(state, out string name) ? name : "none";

		readonly Dictionary<State, string> names = new();

		GameObject owner;
		ParallelTestMachine machine;
		List<string> log;
	};
};
