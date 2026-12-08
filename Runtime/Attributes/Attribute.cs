using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


namespace hoZer
{

	[Serializable]
	public abstract class Modifier { };

	[Serializable]
	public abstract class Modifier<_ValueType> : Modifier
	{
		public abstract void Apply(ref _ValueType value);
	};

	[Serializable]
	public abstract class AttributeTrigger
	{
		public abstract void Execute();
	};

	public struct OnModifier { }
	public struct OnValue { }

	[Serializable]
	public class Attribute<_ValueType, _CacheMode> : AttributeBase where _CacheMode : struct
	{
		public _ValueType Base => @base;

		public delegate void OnModifiy();

		public Attribute() { }

		public Attribute(OnModifiy onModify)
			=> this.onModify = onModify;

		public Attribute(_ValueType value)
			=> @base = value;

		public _ValueType Value
		{
			get
			{
				if (typeof(_CacheMode) == typeof(OnValue))
					return Recalculate();

				if (dirty)
				{
					cachedValue = Recalculate();
					dirty = false;
				}

				return cachedValue;
			}
		}

		public void SetBase(_ValueType value)
		{
			@base = value;
			Invalidate();
		}

		public Modifier<_ValueType> AddModifier(Modifier<_ValueType> modifier)
		{
			modifiers.Add(modifier);
			Invalidate();
			return modifier;
		}

		public void RmvModifier(Modifier<_ValueType> modifier) { modifiers.Remove(modifier); Invalidate(); }
		public void ClearModifiers() { modifiers.Clear(); Invalidate(); }

		public AttributeTrigger AddTrigger(AttributeTrigger trigger)
		{
			triggers.Add(trigger);
			return trigger;
		}

		public AttributeTrigger RmvTrigger(AttributeTrigger trigger)
		{
			triggers.Remove(trigger);
			return trigger;
		}

#if UNITY_EDITOR
		override public string GetValueString() => Value?.ToString() ?? "null";
#endif

		public override void Invalidate()
		{
			dirty = true;
			onModify?.Invoke();
			foreach (var t in triggers) t?.Execute();
			RaiseChanged();
		}

		/// <summary>The value as a number, false for the value types that are not numbers.</summary>
		public override bool TryGetNumbers(
			out double baseValue,
			out double value)
		{
			baseValue = 0.0;
			value = 0.0;

			// bool and string convert without throwing (true is 1.0, "42" is 42.0) and are not
			// numbers here, so the type is checked rather than the conversion attempted.
			if (Base is not IConvertible
			    || Value is not IConvertible
			    || !IsNumeric(typeof(_ValueType)))
				return false;

			try
			{
				baseValue = Convert.ToDouble(Base);
				value = Convert.ToDouble(Value);

				return true;
			}
			catch (Exception)
			{
				return false;
			}
		}

		/// <summary>Writes the base from a number; false for the value types that are not numbers.</summary>
		public override bool TrySetBaseNumber(double value)
		{
			if (default(_ValueType) is not IConvertible
			    || !IsNumeric(typeof(_ValueType)))
				return false;

			try
			{
				SetBase((_ValueType)Convert.ChangeType(value, typeof(_ValueType)));

				return true;
			}
			catch (Exception)
			{
				return false;
			}
		}

		#region Private Functionality

		[SerializeField, FormerlySerializedAs("m_base")]
		_ValueType @base;

		OnModifiy onModify;

		_ValueType cachedValue;
		bool dirty = true;

		_ValueType Recalculate()
		{
			_ValueType value = @base;

			foreach (var m in modifiers)
				if (m is Modifier<_ValueType> typed) typed.Apply(ref value);

			return value;
		}

		static bool IsNumeric(Type type)
			=> Type.GetTypeCode(Nullable.GetUnderlyingType(type) ?? type) is
				TypeCode.Byte or TypeCode.SByte
				or TypeCode.Int16 or TypeCode.UInt16
				or TypeCode.Int32 or TypeCode.UInt32
				or TypeCode.Int64 or TypeCode.UInt64
				or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

		[SerializeReference, FormerlySerializedAs("m_modifiers")]
		List<Modifier> modifiers = new();

		[SerializeReference, FormerlySerializedAs("m_triggers")]
		List<AttributeTrigger> triggers = new();

		#endregion
	};

	[Serializable]
	public class Attribute<_ValueType> : Attribute<_ValueType, OnModifier>
	{
		public Attribute() : base() { }
		public Attribute(OnModifiy onModify) : base(onModify) { }
		public Attribute(_ValueType value) : base(value) { }
	};

	public static class AttributeInt
	{
		public static void AddBase(
			this Attribute<int> attribute,
			int amount)
			=> attribute.SetBase(attribute.Base + amount);
	};

	public class AttributeBase
	{
#if UNITY_EDITOR
		virtual public string GetValueString() { return ""; }
#endif
		public virtual void Invalidate() { }

		/// <summary>Raised on every invalidation. Subscribe in OnEnable and drop it in OnDisable.</summary>
		public event Action Changed;

		protected void RaiseChanged() => Changed?.Invoke();

		/// <summary>See <see cref="Attribute{_ValueType, _CacheMode}.TryGetNumbers"/>.</summary>
		public virtual bool TryGetNumbers(
			out double baseValue,
			out double value)
		{
			baseValue = 0.0;
			value = 0.0;

			return false;
		}

		/// <summary>See <see cref="Attribute{_ValueType, _CacheMode}.TrySetBaseNumber"/>.</summary>
		public virtual bool TrySetBaseNumber(double value) => false;
	};
};
