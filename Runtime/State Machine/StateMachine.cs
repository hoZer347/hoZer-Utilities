namespace hoZer
{
	/// <summary>Plain state machine. Everything it runs on lives in <see cref="StateMachineBase"/>; <see cref="NetStateMachine"/> keeps its own NetworkBehaviour copy.</summary>
	abstract public partial class StateMachine : StateMachineBase
	{ };
};
