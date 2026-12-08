using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	sealed public class HealthTests
	{
		[SetUp]
		public void Make()
		{
			host = new GameObject(nameof(Health));
			health = host.AddComponent<Health>();
			health.Max.SetBase(Max);
		}

		[TearDown]
		public void Clear() => Object.DestroyImmediate(host);

		[Test]
		public void HealthStartsFull()
		{
			Assert.AreEqual(Max, health.Current);
			Assert.AreEqual(1f, health.Fraction);
			Assert.IsTrue(health.Alive);
		}

		[Test]
		public void DamageLowersHealthAndRaisesChanged()
		{
			List<Health> changed = new();

			health.Changed += changed.Add;
			health.TakeDamage(Hit);

			Assert.AreEqual(Max - Hit, health.Current);
			Assert.AreEqual((Max - Hit) / Max, health.Fraction);
			CollectionAssert.AreEqual(new[] { health }, changed);
		}

		[Test]
		public void HealthNeverFallsBelowZero()
		{
			health.TakeDamage(Max * 2f);

			Assert.AreEqual(0f, health.Current);
			Assert.AreEqual(0f, health.Fraction);
			Assert.IsFalse(health.Alive);
		}

		[Test]
		public void DyingRaisesDiedOnce()
		{
			int died = 0;

			health.Died += _ => died++;
			health.TakeDamage(Max);
			health.TakeDamage(Hit);

			Assert.AreEqual(1, died);
		}

		[Test]
		public void DamageShortOfDeathDoesNotRaiseDied()
		{
			int died = 0;

			health.Died += _ => died++;
			health.TakeDamage(Max - Hit);

			Assert.AreEqual(0, died);
		}

		[TestCase(0f)]
		[TestCase(-1f)]
		public void NoDamageChangesNothing(float amount)
		{
			int changed = 0;

			health.Changed += _ => changed++;
			health.TakeDamage(amount);

			Assert.AreEqual(Max, health.Current);
			Assert.AreEqual(0, changed);
		}

		[Test]
		public void RestoreFillsHealthAndRaisesChanged()
		{
			int changed = 0;

			health.TakeDamage(Max);
			health.Changed += _ => changed++;
			health.Restore();

			Assert.AreEqual(Max, health.Current);
			Assert.IsTrue(health.Alive);
			Assert.AreEqual(1, changed);
		}

		[Test]
		public void TheBarFillsToTheHealthLeft()
		{
			HealthBar bar = Bar();

			Assert.AreEqual(1f, Fill(bar));

			health.TakeDamage(Hit);

			Assert.AreEqual((Max - Hit) / Max, Fill(bar));

			health.TakeDamage(Max);

			Assert.AreEqual(0f, Fill(bar));

			health.Restore();

			Assert.AreEqual(1f, Fill(bar));
		}

		[Test]
		public void AModifierOnMaxChangesTheFractionAndRaisesChanged()
		{
			int changed = 0;

			Message(health, EnableMessage);
			health.TakeDamage(Hit);
			health.Changed += _ => changed++;
			health.Max.AddModifier(new Md_AddFloat(Max));

			Assert.AreEqual(Max + Max - Hit, health.Current);
			Assert.AreEqual((Max + Max - Hit) / (Max + Max), health.Fraction);
			Assert.AreEqual(1, changed);
		}

		[Test]
		public void LoweringMaxToTheHealthLostRaisesDiedOnce()
		{
			int died = 0;

			Message(health, EnableMessage);
			health.TakeDamage(Hit);
			health.Died += _ => died++;
			health.Max.SetBase(Hit);
			health.Max.SetBase(0f);

			Assert.IsFalse(health.Alive);
			Assert.AreEqual(1, died);
		}

		[Test]
		public void ADisabledHealthIgnoresChangesToMax()
		{
			int changed = 0;

			Message(health, EnableMessage);
			Message(health, DisableMessage);
			health.Changed += _ => changed++;
			health.Max.SetBase(Hit);

			Assert.AreEqual(0, changed);
		}

		[Test]
		public void TheBarFollowsItsFractionWhenMaxChanges()
		{
			HealthBar bar = Bar();

			Message(health, EnableMessage);
			health.TakeDamage(Hit);
			health.Max.SetBase(Max + Max);

			Assert.AreEqual((Max + Max - Hit) / (Max + Max), Fill(bar));
		}

		[Test]
		public void TheBarRedrawsWhenItsSizeOrLiftChanges()
		{
			HealthBar bar = Bar();

			bar.Size.SetBase(BarSize);
			bar.Lift.SetBase(BarLift);

			Assert.AreEqual((Vector4)BarSize, Block(bar).GetVector(SizeProperty));
			Assert.AreEqual(BarLift, Block(bar).GetFloat(LiftProperty));
		}

		[Test]
		public void AnAttributeMadeFromAValueStartsAtIt()
		{
			Attribute<float> attribute = new(Max);

			Assert.AreEqual(Max, attribute.Base);
			Assert.AreEqual(Max, attribute.Value);
		}

		[Test]
		public void ADisabledBarStopsFollowingItsHealth()
		{
			HealthBar bar = Bar();

			Message(bar, DisableMessage);
			health.TakeDamage(Hit);

			Assert.AreEqual(1f, Fill(bar));
		}

		#region Private Functionality

		const float Max = 4f;
		const float Hit = 1f;
		const float BarLift = 3f;
		const string SizeProperty = "_Size";
		const string LiftProperty = "_Lift";
		const string HealthField = "health";
		const string FillProperty = "_Fill";
		const string EnableMessage = "OnEnable";
		const string DisableMessage = "OnDisable";

		GameObject host;
		Health health;

		HealthBar Bar()
		{
			GameObject child = new(nameof(HealthBar));

			child.transform.SetParent(host.transform);

			HealthBar bar = child.AddComponent<HealthBar>();
			SerializedObject fields = new(bar);

			fields.FindProperty(HealthField).objectReferenceValue = health;
			fields.ApplyModifiedPropertiesWithoutUndo();
			Message(bar, EnableMessage);

			return bar;
		}

		static readonly Vector2 BarSize = new(2f, 0.5f);

		static float Fill(HealthBar bar) => Block(bar).GetFloat(FillProperty);

		static MaterialPropertyBlock Block(HealthBar bar)
		{
			MaterialPropertyBlock block = new();

			bar.GetComponent<MeshRenderer>().GetPropertyBlock(block);

			return block;
		}

		static void Message(
			Component component,
			string name) => component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);

		#endregion
	};
};
