using System;
using System.Collections.Generic;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_Record : State
	{
		public string Name { get; set; }

		public List<string> Log { get; set; } = new();

		public Action<St_Test_Record> Updating { get; set; }

		public override void OnEnter(State lastState) => Log.Add($"{Name} enter");

		public override void OnUpdate()
		{
			Log.Add($"{Name} update");
			Updating?.Invoke(this);
		}

		public override void OnExit(State nextState) => Log.Add($"{Name} exit");
	};
};
