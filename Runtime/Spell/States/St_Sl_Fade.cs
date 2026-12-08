using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	sealed public class St_Sl_Fade : State<St_Spell>
	{
		public override void OnEnter(State lastState) => left = Focus.FadeTime;

		public override void OnUpdate() => Tick(Time.deltaTime);

		public void Tick(float deltaTime)
		{
			left -= deltaTime;

			if (left <= 0f)
				Focus.Despawn();
		}

		#region Private Functionality

		float left;

		#endregion
	};
};
