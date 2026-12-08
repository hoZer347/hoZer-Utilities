using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	sealed public class St_Sf_Walk : State<St_SpriteFacing>
	{
		public override void OnEnter(State lastState)
		{
			stopped = 0f;
			Focus.Show(Focus.Walk);
		}

		public override void OnLateUpdate() => Tick(Time.deltaTime);

		public void Tick(float deltaTime)
		{
			Focus.Sense(deltaTime);
			stopped = Focus.Still ? stopped + deltaTime : 0f;

			if (stopped > Focus.StopDelay)
			{
				SetState<St_Sf_Idle>();
				return;
			};

			Focus.Show(Focus.Walk);
		}

		#region Private Functionality

		float stopped;

		#endregion
	};
};
