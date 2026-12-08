using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	sealed public class St_Se_Burn : StatusEffect
	{
		public Attribute<float> Duration => duration;
		public Attribute<float> TickInterval => tickInterval;
		public Attribute<float> DamagePerTick => damagePerTick;
		public float Remaining => remaining;
		public GameObject Flame => flame;
		public bool Over => remaining <= Tolerance;

		public override void Renew(StatusEffect fresh)
		{
			if (fresh is St_Se_Burn burn)
				remaining = Mathf.Max(remaining, burn.duration.Value);
		}

		public override void OnUpdate()
		{
			Tick(Time.deltaTime);

			if (Over)
				Proceed();
		}

		public void Tick(float deltaTime)
		{
			float step = Mathf.Min(deltaTime, remaining);

			remaining -= step;
			sinceTick += step;

			float interval = tickInterval.Value;

			while (interval > 0f
			       && sinceTick >= interval - Tolerance)
			{
				sinceTick -= interval;

				if (Focus.Health != null)
					Focus.Health.TakeDamage(damagePerTick.Value);
			};
		}

		protected override void Begin()
		{
			remaining = duration.Value;
			sinceTick = 0f;
			flame = Focus.Show(visual);
		}

		protected override void End()
		{
			Focus.Hide(visual, flame);
			flame = null;
		}

		#region Private Functionality

		const float Tolerance = 1e-4f;

		[SerializeField, Tooltip("Seconds the target burns, renewed by each fresh hit")]
		Attribute<float> duration = new(3f);

		[SerializeField, Tooltip("Seconds between burn damage ticks")]
		Attribute<float> tickInterval = new(0.5f);

		[SerializeField, Tooltip("Damage each burn tick deals")]
		Attribute<float> damagePerTick = new(0.5f);

		[SerializeField, Tooltip("Shown at the target's feet while it burns, with its crackle")]
		GameObject visual;

		float remaining;
		float sinceTick;
		GameObject flame;

		#endregion
	};
};
