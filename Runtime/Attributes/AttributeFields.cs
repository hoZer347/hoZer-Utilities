using System;
using System.Collections.Generic;
using System.Reflection;


namespace hoZer
{
	public readonly struct AttributeField
	{
		public readonly string Name;
		public readonly AttributeBase Attribute;

		public AttributeField(
			string name,
			AttributeBase attribute)
		{
			Name = name;
			Attribute = attribute;
		}
	};

	/// <summary>The attributes on an object by reflection, cached per type.</summary>
	public static class AttributeFields
	{
		/// <summary>Every attribute field on the owner, declaration order, private and inherited included.</summary>
		public static IReadOnlyList<AttributeField> Of(object owner)
		{
			if (owner == null)
				return Array.Empty<AttributeField>();

			FieldInfo[] fields = FieldsOf(owner.GetType());
			AttributeField[] found = new AttributeField[fields.Length];

			for (int i = 0; i < fields.Length; i++)
				found[i] = new AttributeField(fields[i].Name, fields[i].GetValue(owner) as AttributeBase);

			return found;
		}

		/// <summary>The attribute-typed fields of a type, declaration order, base classes first. Public for the tests.</summary>
		public static FieldInfo[] FieldsOf(Type type)
		{
			if (type == null)
				return Array.Empty<FieldInfo>();

			if (cache.TryGetValue(type, out FieldInfo[] hit))
				return hit;

			List<FieldInfo> found = new();

			// Base-first, so an inherited stat lists above the subclass's, as the inspector stacks them.
			CollectInto(type, found);

			FieldInfo[] fields = found.ToArray();
			cache[type] = fields;

			return fields;
		}

		/// <summary>Copies every numeric attribute's base across. Only the base: nothing here pushes modifiers, items are asked at read time.</summary>
		public static void CopyBases(
			object from,
			object to)
		{
			if (from == null
			    || to == null
			    || from.GetType() != to.GetType())
				return;

			IReadOnlyList<AttributeField> source = Of(from);
			IReadOnlyList<AttributeField> target = Of(to);

			for (int i = 0; i < source.Count && i < target.Count; i++)
			{
				if (source[i].Name != target[i].Name
				    || source[i].Attribute == null
				    || target[i].Attribute == null)
					continue;

				if (source[i].Attribute.TryGetNumbers(out double baseValue, out _))
					target[i].Attribute.TrySetBaseNumber(baseValue);
			}
		}

		/// <summary>Drops the reflection cache. For tests; the domain reload does it otherwise.</summary>
		public static void Forget() => cache.Clear();

		#region Private Functionality

		static void CollectInto(
			Type type,
			List<FieldInfo> into)
		{
			if (type == null
			    || type == typeof(object))
				return;

			CollectInto(type.BaseType, into);

			// DeclaredOnly: GetFields on a subclass reports inherited fields out of declaration order.
			FieldInfo[] declared = type.GetFields(
				BindingFlags.Instance
				| BindingFlags.Public
				| BindingFlags.NonPublic
				| BindingFlags.DeclaredOnly);

			// MetadataToken is source order; GetFields makes no ordering promise at all.
			Array.Sort(declared, (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));

			foreach (FieldInfo field in declared)
				if (typeof(AttributeBase).IsAssignableFrom(field.FieldType))
					into.Add(field);
		}

		static readonly Dictionary<Type, FieldInfo[]> cache = new();

		#endregion
	};
};
