using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	sealed public class St_Sf_Idle : State<St_SpriteFacing>
	{
		public override void OnEnter(State lastState) => Focus.Show(Focus.Idle);

		public override void OnLateUpdate() => Tick(Time.deltaTime);

		public void Tick(float deltaTime)
		{
			Focus.Sense(deltaTime);

			if (Focus.Fast)
			{
				SetState<St_Sf_Walk>();
				return;
			};

			Focus.Show(Focus.Idle);
		}
	};
};
