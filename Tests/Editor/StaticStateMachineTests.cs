using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class StaticStateMachineTests
	{
		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(StaticStateMachineTests));
			host = owner.AddComponent<StaticStateMachine>();
			InstanceField.SetValue(null, host);
		}

		[TearDown]
		public void TearDown()
		{
			InstanceField.SetValue(null, null);
			Object.DestroyImmediate(owner);
		}

		[Test]
		public void PushQueuesOnTheHost()
		{
			St_Test_Record pushed = StaticStateMachine.Push<St_Test_Record>();

			Assert.AreSame(pushed, host.Inspect.Queued.Single());
		}

		[Test]
		public void PushedStateRunsOnProceed()
		{
			St_Test_Record pushed = StaticStateMachine.Push(new St_Test_Record());

			StaticStateMachine.Proceed();

			Assert.AreSame(pushed, StaticStateMachine.Current);
			Assert.AreSame(host, pushed.stateMachine);
		}

		[Test]
		public void PushFirstGoesAheadOfPush()
		{
			StaticStateMachine.Push<St_Test_Record>();
			St_Test_Record first = StaticStateMachine.PushFirst(new St_Test_Record());
			St_Test_Record made = StaticStateMachine.PushFirst<St_Test_Record>();

			Assert.AreSame(made, host.Inspect.Queued[0]);
			Assert.AreSame(first, host.Inspect.Queued[1]);
		}

		[Test]
		public void SetStateReplacesTheRunningState()
		{
			St_Test_Record running = StaticStateMachine.SetState<St_Test_Record>();
			St_Test_Record next = StaticStateMachine.SetState(Record("b"));

			Assert.AreNotSame(running, StaticStateMachine.Current);
			Assert.AreSame(next, StaticStateMachine.Current);
		}

		[Test]
		public void SetStateWithSeveralStatesRunsThemAsOneGroup()
		{
			(St_Test_Count made, St_Test_Record a, St_Test_Record b) = StaticStateMachine.SetState<St_Test_Count, St_Test_Record, St_Test_Record>(Record("a"), Record("b"));

			CollectionAssert.AreEqual(new State[] { made, a, b }, StateMachineCore.SubStatesOf(StaticStateMachine.Current));
		}

		[Test]
		public void PushWithSeveralStatesQueuesAGroupLast()
		{
			StaticStateMachine.Push<St_Test_Record>();
			(St_Test_Record a, St_Test_Record b) = StaticStateMachine.Push(Record("a"), Record("b"));

			CollectionAssert.AreEqual(new State[] { a, b }, StateMachineCore.SubStatesOf(host.Inspect.Queued[1]));
		}

		[Test]
		public void TypedPushQueuesCreatedAndPassedStatesOnTheHost()
		{
			St_Test_Record passed = Record("p");

			(St_Test_Count made, St_Test_Record same) = StaticStateMachine.Push<St_Test_Count, St_Test_Record>(passed);
			StaticStateMachine.Proceed();

			Assert.AreSame(passed, same);
			Assert.AreSame(host, made.stateMachine);
			Assert.AreSame(host, passed.stateMachine);
			CollectionAssert.AreEqual(new State[] { made, passed }, StateMachineCore.SubStatesOf(StaticStateMachine.Current));
		}

		[Test]
		public void PushFirstWithSeveralStatesQueuesAGroupNext()
		{
			StaticStateMachine.Push<St_Test_Record>();
			(St_Test_Count made, St_Test_Record c) = StaticStateMachine.PushFirst<St_Test_Count, St_Test_Record>(Record("c"));
			(St_Test_Record a, St_Test_Record b) = StaticStateMachine.PushFirst(Record("a"), Record("b"));

			CollectionAssert.AreEqual(new State[] { a, b }, StateMachineCore.SubStatesOf(host.Inspect.Queued[0]));
			CollectionAssert.AreEqual(new State[] { made, c }, StateMachineCore.SubStatesOf(host.Inspect.Queued[1]));
		}

		[Test]
		public void AddParallelJoinsTheRunningState()
		{
			St_Test_Record running = StaticStateMachine.SetState(Record("a"));
			St_Test_Record added = StaticStateMachine.AddParallel(Record("b"));
			St_Test_Record made = StaticStateMachine.AddParallel<St_Test_Record>();

			CollectionAssert.AreEqual(new State[] { running, added, made }, StateMachineCore.SubStatesOf(StaticStateMachine.Current));
		}

		[Test]
		public void ClearEmptiesTheQueue()
		{
			StaticStateMachine.Push<St_Test_Record>();
			StaticStateMachine.Clear();

			Assert.IsEmpty(host.Inspect.Queued);
		}

		[Test]
		public void DisableThenEnableResumes()
		{
			St_Test_Record running = StaticStateMachine.SetState(Record("a"));

			StaticStateMachine.Disable();

			Assert.IsTrue(host.Inspect.IsDisabled);
			Assert.IsNull(StaticStateMachine.Current);

			StaticStateMachine.Enable();

			Assert.IsFalse(host.Inspect.IsDisabled);
			Assert.AreSame(running, StaticStateMachine.Current);
		}

		[Test]
		public void AStateDrivesTheStaticMachineThroughItsOwner()
		{
			St_Test_Record first = Record("a");
			St_Test_Record next = Record("b");
			first.Updating = state =>
			{
				state.stateMachine.Push(next);
				state.stateMachine.Proceed();
			};

			StaticStateMachine.SetState(first);
			host.Inspect.Tick(0f);

			Assert.AreSame(next, StaticStateMachine.Current);
		}

		[Test]
		public void WithoutAHostCurrentIsNull()
		{
			InstanceField.SetValue(null, null);

			Assert.IsNull(StaticStateMachine.Current);
			Assert.IsNull(InstanceField.GetValue(null));
		}

		[Test]
		public void TheHostIsNotPublic()
		{
			const BindingFlags AnyPublic = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

			Assert.IsNull(typeof(StaticStateMachine).GetProperty(InstanceName, AnyPublic));
			Assert.IsEmpty(typeof(StaticStateMachine).GetFields(AnyPublic).Where(static field => field.FieldType == typeof(StaticStateMachine)));
			Assert.IsEmpty(typeof(StaticStateMachine).GetProperties(AnyPublic).Where(static property => property.PropertyType == typeof(StaticStateMachine)));
		}

		[Test]
		public void TheWindowShowsTheHostWhilePlaying()
		{
			Assert.AreSame(host, StaticStateMachineWindow.Target(true));
		}

		[Test]
		public void WithADestroyedHostCurrentIsNull()
		{
			Object.DestroyImmediate(host);

			Assert.IsNull(StaticStateMachine.Current);
		}

		[Test]
		public void WithoutAHostOperationsThrow()
		{
			InstanceField.SetValue(null, null);

			Assert.Throws<InvalidOperationException>(() => StaticStateMachine.Push<St_Test_Record>());
			Assert.Throws<InvalidOperationException>(() => StaticStateMachine.Proceed());
			Assert.Throws<InvalidOperationException>(StaticStateMachine.Clear);
		}

		[Test]
		public void EveryOperationIsStatic()
		{
			MethodInfo[] operations = typeof(IStateMachine)
				.GetMethods()
				.Where(static method => !method.IsSpecialName
				                        && !EditorHooks.Contains(method.Name))
				.ToArray();

			Assert.IsNotEmpty(operations);

			foreach (MethodInfo operation in operations)
				Assert.IsTrue(HasStaticTwin(operation), operation.ToString());

			Assert.IsNotNull(typeof(StaticStateMachine).GetProperty(nameof(IStateMachine.Current), BindingFlags.Public | BindingFlags.Static));
		}

		[Test]
		public void EveryGroupOverloadIsStatic()
		{
			MethodInfo[] operations = typeof(GroupExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static);

			Assert.IsNotEmpty(operations);

			foreach (MethodInfo operation in operations)
				Assert.IsTrue(HasStaticTwin(operation, ExtensionReceiver), operation.ToString());
		}

		static bool HasStaticTwin(
			MethodInfo operation,
			int skipped = 0)
			=> typeof(StaticStateMachine)
				.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
				.Any(method => method.Name == operation.Name
				               && method.ReturnType.Name == operation.ReturnType.Name
				               && method.GetGenericArguments().Length == operation.GetGenericArguments().Length
				               && method.GetParameters().Select(static p => p.ParameterType.Name)
					               .SequenceEqual(operation.GetParameters().Skip(skipped).Select(static p => p.ParameterType.Name)));

		static St_Test_Record Record(string name) => new() { Name = name };

		const string InstanceName = "Instance";

		const int ExtensionReceiver = 1;

		static readonly FieldInfo InstanceField = typeof(StaticStateMachine).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

		static readonly string[] EditorHooks = { nameof(IStateMachine.FlushStateHistory) };

		GameObject owner;
		StaticStateMachine host;
	};
};
