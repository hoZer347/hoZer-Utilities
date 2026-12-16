using System;


namespace hoZer
{
	// Generic so the start state dropdown, which skips generic types, never lists it.
	[Serializable]
	sealed public class St_Test_TypedFocus<_Focus> : State<_Focus>
		where _Focus : class, IStateMachine
	{
		public _Focus Seen => Focus;
	};
};
