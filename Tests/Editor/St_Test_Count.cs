using System;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_Count : State
	{
		public int Entered { get; private set; }

		public int Updated { get; private set; }

		public override void OnEnter(State lastState) => Entered++;

		public override void OnUpdate() => Updated++;
	};
};
