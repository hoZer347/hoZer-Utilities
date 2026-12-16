using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class FocusTests
	{
		const string FocusName = "Focus";

		const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

		GameObject owner;
		StaticStateMachine host;

		// StaticStateMachine hides the instance API behind its static one.
		StateMachineBase Machine => host;

		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(FocusTests));
			host = owner.AddComponent<StaticStateMachine>();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(owner);

		[Test]
		public void APlainStateFocusesItsMachine()
		{
			St_Test_Focus state = Machine.SetState(new St_Test_Focus());

			Assert.AreSame(host, state.Seen);
		}

		[Test]
		public void APlainStateReachesMonoBehaviourMembersThroughFocus()
		{
			St_Test_Focus state = Machine.SetState(new St_Test_Focus());
			MonoBehaviour behaviour = state.Seen;

			Assert.AreSame(owner.transform, behaviour.transform);
			Assert.AreSame(host, state.Seen.GetComponent<StaticStateMachine>());
		}

		[Test]
		public void ATypedStateFocusesItsMachineAsItsType()
		{
			St_Test_TypedFocus<StaticStateMachine> state = Machine.SetState(new St_Test_TypedFocus<StaticStateMachine>());

			Assert.AreSame(host, state.Seen);
		}

		[Test]
		public void FocusIsNullOnAMachineThatIsNotAComponent()
		{
			ParallelTestMachine machine = new(owner);
			St_Test_Focus state = machine.SetState(new St_Test_Focus());

			Assert.AreSame(machine, state.stateMachine);
			Assert.IsNull(state.Seen);
		}

		[Test]
		public void FocusIsDeclaredOnThePlainState()
		{
			Assert.IsNotNull(typeof(State).GetProperty(FocusName, Declared));
		}

		[Test]
		public void ATypedStateKeepsItsFocusOnAMachineOutsideTheBase()
		{
			ParallelTestMachine machine = new(owner);
			St_Test_TypedFocus<ParallelTestMachine> state = machine.SetState(new St_Test_TypedFocus<ParallelTestMachine>());

			Assert.AreSame(machine, state.Seen);
		}

		[Test]
		public void StateMachineBaseIsAMonoBehaviourStateMachine()
		{
			Assert.IsTrue(typeof(MonoBehaviour).IsAssignableFrom(typeof(StateMachineBase)));
			Assert.IsTrue(typeof(IStateMachine).IsAssignableFrom(typeof(StateMachineBase)));
			Assert.IsTrue(typeof(StateMachineBase).IsAssignableFrom(typeof(StateMachine)));
		}
	};
};
