using System;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_PushFamily : State
	{
		public St_Test_Record Passed { get; set; }

		public (St_Test_Count Made, St_Test_Count Second, St_Test_Record Passed) Pushed { get; private set; }

		public override void OnUpdate() => Pushed = Push<St_Test_Count, St_Test_Count, St_Test_Record>(Passed);
	};
};
