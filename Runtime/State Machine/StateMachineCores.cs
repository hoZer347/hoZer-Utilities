using System;


namespace hoZer
{
	interface IStateMachineCoreOwner
	{
		StateMachineCore Core { get; }
	};

	static class StateMachineCores
	{
		const string NoCoreMessage = "Typed groups need a machine built on StateMachineCore.";

		static public StateMachineCore Of(IStateMachine machine)
			=> (machine as IStateMachineCoreOwner)?.Core ?? throw new NotSupportedException(NoCoreMessage);
	};
};
