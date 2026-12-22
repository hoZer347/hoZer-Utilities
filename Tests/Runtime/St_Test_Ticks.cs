using System;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_Ticks : State
	{
		public int Updates { get; private set; }

		public int Physics { get; private set; }

		public int Lates { get; private set; }

		public override void OnUpdate() => Updates++;

		public override void OnPhysics() => Physics++;

		public override void OnLateUpdate() => Lates++;
	};
};
