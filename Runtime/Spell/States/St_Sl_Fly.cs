using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	sealed public class St_Sl_Fly : State<St_Spell>
	{
		public Vector3 Aim => aim;
		public bool Tracking => tracking != null;

		public override void OnEnter(State lastState)
		{
			tracking = Focus.Target;

			if (tracking == null)
				return;

			aim = tracking.transform.position;
			tracking.Died += Lose;
		}

		public override void OnExit(State nextState) => Release();

		public override void OnUpdate() => Tick(Time.deltaTime);

		public void Tick(float deltaTime)
		{
			if (tracking != null
			    && !tracking.gameObject.activeInHierarchy)
				Release();

			if (tracking != null)
				aim = tracking.transform.position;

			Vector3 position = Focus.transform.position;
			Vector2 gap = new(aim.x - position.x, aim.z - position.z);
			float step = Focus.Speed.Value * deltaTime;

			if (gap.magnitude > step + Focus.HitRadius.Value)
			{
				Vector2 move = gap.normalized * step;

				Focus.transform.position = position + new Vector3(move.x, 0f, move.y);
				return;
			};

			Focus.transform.position = new Vector3(aim.x, position.y, aim.z);

			if (tracking != null)
				Focus.Hit();
			else
				Focus.Fade();
		}

		#region Private Functionality

		Health tracking;
		Vector3 aim;

		void Lose(Health _) => Release();

		void Release()
		{
			if (tracking != null)
				tracking.Died -= Lose;

			tracking = null;
		}

		#endregion
	};
};
