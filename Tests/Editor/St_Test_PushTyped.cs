using System;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_PushTyped : State
	{
		public State Passed { get; set; }

		public (St_Test_Count Made, State Passed) Pushed { get; private set; }

		public override void OnUpdate() => Pushed = PushParallel<St_Test_Count>(Passed);
	};
};
