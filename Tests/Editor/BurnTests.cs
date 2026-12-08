using NUnit.Framework;
using System.Reflection;
using UnityEngine;


namespace hoZer
{
	sealed public class BurnTests
	{
		[SetUp]
		public void Make()
		{
			host = new GameObject(nameof(BurnTests));
			health = host.AddComponent<Health>();
			effects = host.AddComponent<St_StatusEffects>();
			visual = new GameObject(VisualName);
			health.Max.SetBase(Max);
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(host);
			Object.DestroyImmediate(visual);
		}

		[Test]
		public void ApplyingABurnStartsIt()
		{
			effects.Apply(Burn());

			Assert.IsNotNull(effects.Find<St_Se_Burn>());
			Assert.AreEqual(1, effects.Active.Count);
			Assert.AreEqual(Duration, effects.Find<St_Se_Burn>().Remaining);
		}

		[Test]
		public void ABurnDealsItsDamageOnceEachTick()
		{
			effects.Apply(Burn());

			Tick(Interval - Margin);

			Assert.AreEqual(Max, health.Current);

			Tick(Margin);

			Assert.AreEqual(Max - Damage, health.Current, Tolerance);

			Tick(Interval);

			Assert.AreEqual(Max - Damage * 2f, health.Current, Tolerance);
		}

		[Test]
		public void ABurnEndsAfterItsDurationHavingDealtEveryTick()
		{
			effects.Apply(Burn());

			for (int i = 0; i < Steps; i++)
				Tick(Duration / Steps);

			Assert.IsNull(effects.Find<St_Se_Burn>());
			Assert.AreEqual(Max - Damage * Ticks, health.Current, Tolerance);
		}

		[Test]
		public void ABurnEndingLeavesTheMachineReadyForTheNext()
		{
			effects.Apply(Burn());
			Tick(Duration);
			effects.Apply(Burn());
			Tick(Interval);

			Assert.IsNotNull(effects.Find<St_Se_Burn>());
			Assert.AreEqual(Max - Damage * (Ticks + 1), health.Current, Tolerance);
		}

		[Test]
		public void ABurnIsRenewedNotStacked()
		{
			effects.Apply(Burn());
			Tick(Interval);
			effects.Apply(Burn());

			Assert.AreEqual(1, effects.Active.Count);
			Assert.AreEqual(Duration, effects.Find<St_Se_Burn>().Remaining, Tolerance);

			Tick(Interval);

			Assert.AreEqual(Max - Damage * 2f, health.Current, Tolerance);
		}

		[Test]
		public void AShorterBurnDoesNotCutALongerOneShort()
		{
			effects.Apply(Burn());
			effects.Apply(Burn(Interval));

			Assert.AreEqual(Duration, effects.Find<St_Se_Burn>().Remaining, Tolerance);
		}

		[Test]
		public void ABurnShowsItsVisualAtTheFeetUntilItEnds()
		{
			effects.Apply(Burn());

			GameObject flame = effects.Find<St_Se_Burn>().Flame;

			Assert.IsNotNull(flame);
			Assert.AreSame(host.transform, flame.transform.parent);
			Assert.IsTrue(flame.activeSelf);

			Tick(Duration);

			Assert.IsFalse(flame.activeSelf);
		}

		[Test]
		public void ARenewedBurnReusesItsVisual()
		{
			effects.Apply(Burn());
			Tick(Duration);
			effects.Apply(Burn());

			Assert.AreEqual(1, host.transform.childCount);
			Assert.IsTrue(host.transform.GetChild(0).gameObject.activeSelf);
		}

		[Test]
		public void TakingTheHostFromAPoolPutsOutItsBurns()
		{
			effects.Apply(Burn());

			GameObject flame = effects.Find<St_Se_Burn>().Flame;

			effects.OnTaken();

			Assert.AreEqual(0, effects.Active.Count);
			Assert.IsFalse(flame.activeSelf);
		}

		[Test]
		public void ABurnKeepsTickingAfterTheHostDiesWithoutDamagingIt()
		{
			effects.Apply(Burn());
			health.TakeDamage(Max);

			Assert.DoesNotThrow(() => Tick(Duration));
			Assert.AreEqual(0f, health.Current);
			Assert.IsNull(effects.Find<St_Se_Burn>());
		}

		[Test]
		public void ABurnDamageModifierBurnsHarder()
		{
			St_Se_Burn burn = Burn();

			burn.DamagePerTick.AddModifier(new Md_AddFloat(Damage));
			effects.Apply(burn);
			Tick(Interval);

			Assert.AreEqual(Max - Damage * 2f, health.Current, Tolerance);
		}

		[Test]
		public void ABurnWithoutAVisualStillBurns()
		{
			visual = null;
			effects.Apply(Burn());
			Tick(Interval);

			Assert.AreEqual(Max - Damage, health.Current, Tolerance);
		}

		#region Private Functionality

		const float Max = 10f;
		const float Duration = 2f;
		const float Interval = 0.5f;
		const float Damage = 1f;
		const float Margin = 0.01f;
		const float Tolerance = 1e-4f;
		const int Ticks = 4;
		const int Steps = 40;
		const string VisualName = "Flame";
		const string VisualField = "visual";
		const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

		GameObject host;
		GameObject visual;
		Health health;
		St_StatusEffects effects;

		St_Se_Burn Burn(float duration = Duration)
		{
			St_Se_Burn burn = new();

			burn.Duration.SetBase(duration);
			burn.TickInterval.SetBase(Interval);
			burn.DamagePerTick.SetBase(Damage);
			typeof(St_Se_Burn).GetField(VisualField, Hidden).SetValue(burn, visual);

			return burn;
		}

		void Tick(float deltaTime)
		{
			St_Se_Burn burn = effects.Find<St_Se_Burn>();

			if (burn == null)
				return;

			burn.Tick(deltaTime);

			if (burn.Over)
				effects.Inspect.Tick(0f);
		}

		#endregion
	};
};
