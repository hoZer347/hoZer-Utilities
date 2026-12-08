using System.Reflection;
using NUnit.Framework;


namespace hoZer
{
	sealed public class StateReferenceTests
	{
		const string StateField = "_state";

		[Test]
		public void TheFirstCreateReturnsTheHeldState()
		{
			St_Test_Record held = new() { Name = "held" };
			StateReference reference = Holding(held);

			Assert.AreSame(held, reference.Create());
		}

		[Test]
		public void LaterCreatesReturnSeparateCopies()
		{
			St_Test_Record held = new() { Name = "held" };
			StateReference reference = Holding(held);
			State first = reference.Create();
			State second = reference.Create();
			State third = reference.Create();

			Assert.AreNotSame(first, second);
			Assert.AreNotSame(second, third);
			Assert.IsInstanceOf<St_Test_Record>(second);
		}

		[Test]
		public void AnEmptyReferenceCreatesNothing() => Assert.IsNull(new StateReference().Create());

		#region Private Functionality

		static StateReference Holding(State state)
		{
			StateReference reference = new();

			typeof(StateReference).GetField(StateField, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reference, state);

			return reference;
		}

		#endregion
	};
};
