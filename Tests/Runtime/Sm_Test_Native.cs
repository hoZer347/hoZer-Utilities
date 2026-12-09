namespace hoZer
{
	sealed public class Sm_Test_Native : StateMachine<Sm_Test_Native>
	{
		public int Updates { get; private set; }

		public int Physics { get; private set; }

		public int Lates { get; private set; }

		protected override void OnUpdate() => Updates++;

		protected override void OnPhysics() => Physics++;

		protected override void OnLateUpdate() => Lates++;
	};
};
