using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	sealed public class SpellTests
	{
		[SetUp]
		public void Make()
		{
			target = new GameObject(TargetName);
			health = target.AddComponent<Health>();
			effects = target.AddComponent<St_StatusEffects>();
			target.transform.position = new Vector3(Gap, 0f, 0f);

			caster = new GameObject(nameof(SpellTests));
			body = new GameObject(BodyName);
			body.transform.SetParent(caster.transform);
			spell = caster.AddComponent<St_Spell>();

			SerializedObject spellFields = new(spell);

			spellFields.FindProperty(BodyField).objectReferenceValue = body;
			spellFields.FindProperty(EffectField).FindPropertyRelative(TemplateField).managedReferenceValue = new St_Se_Burn();
			spellFields.ApplyModifiedPropertiesWithoutUndo();
			spell.Speed.SetBase(Speed);
			spell.HitRadius.SetBase(Radius);
			spell.ImpactDamage.SetBase(Damage);
			health.Max.SetBase(Max);
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(target);
			Object.DestroyImmediate(caster);
		}

		[Test]
		public void ASpellFliesFlatTowardsItsTarget()
		{
			spell.Launch(health);
			Tick(StepTime);

			Assert.IsInstanceOf<St_Sl_Fly>(spell.Current);
			Assert.AreEqual(Speed * StepTime, caster.transform.position.x, Tolerance);
			Assert.AreEqual(0f, caster.transform.position.z, Tolerance);
		}

		[Test]
		public void ASpellHitsWhenItReachesItsTarget()
		{
			spell.Launch(health);
			Fly();

			Assert.AreEqual(Max - Damage, health.Current, Tolerance);
			Assert.IsNotNull(effects.Find<St_Se_Burn>());
			Assert.IsInstanceOf<St_Sl_Fade>(spell.Current);
			Assert.IsFalse(body.activeSelf);
		}

		[Test]
		public void ASpellPutsOnItsBurnAsSet()
		{
			SerializedObject spellFields = new(spell);
			St_Se_Burn template = (St_Se_Burn)spellFields.FindProperty(EffectField).FindPropertyRelative(TemplateField).managedReferenceValue;

			template.Duration.SetBase(BurnDuration);
			spell.Launch(health);
			Fly();

			Assert.AreEqual(BurnDuration, effects.Find<St_Se_Burn>().Remaining, Tolerance);
		}

		[Test]
		public void ADamageModifierHitsHarder()
		{
			spell.ImpactDamage.AddModifier(new Md_AddFloat(Damage));
			spell.Launch(health);
			Fly();

			Assert.AreEqual(Max - Damage * 2f, health.Current, Tolerance);
		}

		[Test]
		public void ASpellFollowsATargetThatMoves()
		{
			spell.Launch(health);
			Tick(StepTime);
			target.transform.position = new Vector3(0f, 0f, Gap);
			Fly();

			Assert.AreEqual(Max - Damage, health.Current, Tolerance);
			Assert.AreEqual(Gap, caster.transform.position.z, Tolerance);
		}

		[Test]
		public void ASpellWhoseTargetDiesFliesOnToWhereItWasAndFizzles()
		{
			spell.Launch(health);
			Tick(StepTime);
			health.TakeDamage(Max);
			Fly();

			Assert.IsInstanceOf<St_Sl_Fade>(spell.Current);
			Assert.IsNull(effects.Find<St_Se_Burn>());
			Assert.AreEqual(Gap, caster.transform.position.x, Tolerance);
		}

		[Test]
		public void ASpellWhoseTargetIsDisabledFizzles()
		{
			spell.Launch(health);
			Tick(StepTime);
			target.SetActive(false);
			Fly();

			Assert.IsInstanceOf<St_Sl_Fade>(spell.Current);
			Assert.AreEqual(Max, health.Current);
		}

		[Test]
		public void ALaunchedSpellShowsItsBody()
		{
			body.SetActive(false);
			spell.Launch(health);

			Assert.IsTrue(body.activeSelf);
		}

		[Test]
		public void AFadedSpellGoesBackToItsPool()
		{
			PrefabPool pool = new(caster);
			GameObject taken = pool.Take(Vector3.zero, Quaternion.identity);
			St_Spell pooled = taken.GetComponent<St_Spell>();

			pooled.Pool = pool;
			pooled.Launch(health);

			for (int i = 0; i < FlightSteps
			                && taken.activeSelf; i++)
				Tick(pooled, StepTime);

			Assert.IsFalse(taken.activeSelf);
			Assert.IsNull(pooled.Target);

			pool.Clear();
		}

		#region Private Functionality

		const float Gap = 2f;
		const float Speed = 4f;
		const float Radius = 0.25f;
		const float Damage = 1f;
		const float Max = 10f;
		const float BurnDuration = 7f;
		const float StepTime = 0.1f;
		const float Tolerance = 1e-4f;
		const int FlightSteps = 20;
		const string TargetName = "Target";
		const string BodyName = "Body";
		const string BodyField = "body";
		const string EffectField = "effect";
		const string TemplateField = "_state";

		GameObject target;
		GameObject caster;
		GameObject body;
		Health health;
		St_StatusEffects effects;
		St_Spell spell;

		void Tick(float deltaTime) => Tick(spell, deltaTime);

		static void Tick(
			St_Spell ticked,
			float deltaTime)
		{
			if (ticked.Current is St_Sl_Fly fly)
				fly.Tick(deltaTime);
			else if (ticked.Current is St_Sl_Fade fade)
				fade.Tick(deltaTime);
		}

		void Fly()
		{
			for (int i = 0; i < FlightSteps
			                && spell.Current is St_Sl_Fly; i++)
				Tick(StepTime);
		}

		#endregion
	};
};
