using System;
using UnityEngine;
using UnityEngine.Serialization;


namespace hoZer
{
	[Serializable]
	public class Md_AddInt : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_value")] int value;

		Md_AddInt() { }
		public Md_AddInt(int value) { this.value = value; }

		public override void Apply(ref int v) => v += value;
	};

	[Serializable]
	public class Md_MulInt : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_multiplier")] float multiplier;

		Md_MulInt() { }
		public Md_MulInt(float multiplier) { this.multiplier = multiplier; }

		public override void Apply(ref int v) => v = (int)(v * multiplier);
	};

	/// <summary>Multiplies with rounding. Prefer it over <see cref="Md_MulInt"/>, which truncates and eats the whole bonus on small numbers.</summary>
	[Serializable]
	public class Md_ScaleInt : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_multiplier")] float multiplier;

		Md_ScaleInt() { }
		public Md_ScaleInt(float multiplier) { this.multiplier = multiplier; }

		public override void Apply(ref int v)
		{
			int scaled = (int)Math.Round(v * (double)multiplier, MidpointRounding.AwayFromZero);

			// A multiplier above one must move the stat by at least a point, or the bonus did not happen.
			v = multiplier > 1f && v > 0 && scaled <= v ? v + 1 : scaled;
		}
	};

	[Serializable]
	public class Md_ClampInt : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_min")] int min;
		[SerializeField, FormerlySerializedAs("m_max")] int max;

		Md_ClampInt() { }
		public Md_ClampInt(
			int min,
			int max) { this.min = min; this.max = max; }

		public override void Apply(ref int v) => v = Math.Max(min, Math.Min(max, v));
	};

	[Serializable]
	public class Md_AddFloat : Modifier<float>
	{
		[SerializeField, FormerlySerializedAs("m_value")] float value;

		Md_AddFloat() { }
		public Md_AddFloat(float value) { this.value = value; }

		public override void Apply(ref float v) => v += value;
	};

	[Serializable]
	public class Md_MulFloat : Modifier<float>
	{
		[SerializeField, FormerlySerializedAs("m_multiplier")] float multiplier;

		Md_MulFloat() { }
		public Md_MulFloat(float multiplier) { this.multiplier = multiplier; }

		public override void Apply(ref float v) => v *= multiplier;
	};

	[Serializable]
	public class Md_ClampFloat : Modifier<float>
	{
		[SerializeField, FormerlySerializedAs("m_min")] float min;
		[SerializeField, FormerlySerializedAs("m_max")] float max;

		Md_ClampFloat() { }
		public Md_ClampFloat(
			float min,
			float max) { this.min = min; this.max = max; }

		public override void Apply(ref float v) => v = Math.Max(min, Math.Min(max, v));
	};

	[Serializable]
	public class Md_SetString : Modifier<string>
	{
		[SerializeField, FormerlySerializedAs("m_value")] string value;

		Md_SetString() { }
		public Md_SetString(string value) { this.value = value; }

		public override void Apply(ref string v) => v = value;
	};

	[Serializable]
	public class Md_AppendString : Modifier<string>
	{
		[SerializeField, FormerlySerializedAs("m_value")] string value;

		Md_AppendString() { }
		public Md_AppendString(string value) { this.value = value; }

		public override void Apply(ref string v) => v += value;
	};

	[Serializable]
	public class Md_Damage : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_damage")] int damage;

		public override void Apply(ref int v)
		{
			v -= damage;
		}

		public Md_Damage(int damage)
			=> this.damage = damage;
	};

	[Serializable]
	public class Md_Heal : Modifier<int>
	{
		[SerializeField, FormerlySerializedAs("m_healing")] int healing;

		public override void Apply(ref int v)
		{
			v += healing;
		}
	};
};
