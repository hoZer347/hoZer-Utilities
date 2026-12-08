using UnityEngine;


namespace hoZer
{
	[RequireComponent(typeof(AudioSource))]
	sealed public class St_Spell : StateMachine<St_Spell>, IPoolable
	{
		public Health Target => target;
		public Attribute<float> Speed => speed;
		public Attribute<float> HitRadius => hitRadius;
		public Attribute<float> ImpactDamage => impactDamage;
		public float FadeTime => impact != null ? impact.length : 0f;
		public PrefabPool Pool { get; set; }

		public void Launch(Health aimedAt)
		{
			target = aimedAt;
			SetBody(true);
			SetState<St_Sl_Fly>();
		}

		public void Hit()
		{
			if (target != null)
			{
				target.TakeDamage(impactDamage.Value);

				if (target.TryGetComponent(out St_StatusEffects effects))
					effects.Apply(effect?.Create() as StatusEffect);
			};

			if (impact != null)
				Audio.PlayOneShot(impact, Mathf.Clamp01(impactVolume.Value));

			Fade();
		}

		public void Fade()
		{
			target = null;
			SetBody(false);
			SetState<St_Sl_Fade>();
		}

		public void Despawn()
		{
			if (Pool == null
			    || !Pool.Return(gameObject))
				Destroy(gameObject);
		}

		public void OnTaken() { }

		public void OnReturned()
		{
			target = null;
			Clear();
		}

		#region Private Functionality

		Health target;
		AudioSource audioSource;

		AudioSource Audio => audioSource != null ? audioSource : audioSource = GetComponent<AudioSource>();

		[SerializeField, Tooltip("Flat distance the spell covers each second")]
		Attribute<float> speed = new(8f);

		[SerializeField, Tooltip("Flat distance from the target's feet at which the spell hits")]
		Attribute<float> hitRadius = new(0.25f);

		[SerializeField, Tooltip("Damage dealt the moment the spell hits")]
		Attribute<float> impactDamage = new(0f);

		[SerializeField, Tooltip("Status effect the spell puts on what it hits")]
		StateReference effect;

		[SerializeField, Tooltip("Hidden once the spell lands, while its impact sound plays out")]
		GameObject body;

		[SerializeField, Tooltip("Played where the spell lands")]
		AudioClip impact;

		[SerializeField, Tooltip("Volume of the impact sound, from 0 to 1")]
		Attribute<float> impactVolume = new(1f);

		void SetBody(bool shown)
		{
			if (body != null)
				body.SetActive(shown);
		}

		#endregion
	};
};
