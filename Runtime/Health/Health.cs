using System;
using UnityEngine;


namespace hoZer
{
	[DisallowMultipleComponent]
	sealed public class Health : MonoBehaviour
	{
		public event Action<Health> Changed;
		public event Action<Health> Died;

		[Tooltip("Health this starts with, and is restored to")]
		public Attribute<float> Max = new(10f);

		public float Current => Mathf.Max(0f, Max.Value - lost);
		public float Fraction => Max.Value > 0f ? Current / Max.Value : 0f;
		public bool Alive => Current > 0f;

		public void TakeDamage(float amount)
		{
			if (!Alive
			    || amount <= 0f)
				return;

			lost += amount;
			Report();
		}

		public void Restore()
		{
			lost = 0f;
			Report();
		}

		#region Private Functionality

		float lost;
		bool wasAlive = true;

		void OnEnable()
		{
			wasAlive = Alive;
			Max.Changed += Report;
		}

		void OnDisable() => Max.Changed -= Report;

		void Report()
		{
			bool alive = Alive;
			bool died = wasAlive && !alive;

			wasAlive = alive;
			Changed?.Invoke(this);

			if (died)
				Died?.Invoke(this);
		}

		#endregion
	};
};
