using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;


namespace hoZer
{
	/// <summary>Converts between the TextAsset a field stores and the <see cref="TypedTextAsset"/> it was declared as. CodeGen calls these around every read and write.</summary>
	static public class TypedTextAssets
	{
		static readonly ConditionalWeakTable<TextAsset, List<TypedTextAsset>> copiesOf = new();
		static readonly ConditionalWeakTable<TextAsset, TextAsset> sourceOf = new();

		/// <summary>The stored text as a T: the same instance on every read, until the text unloads.</summary>
		static public T Read<T>(TextAsset stored) where T : TypedTextAsset
		{
			if (stored == null)
				return null;

			if (stored is T typed)
				return typed;

			List<TypedTextAsset> copies = FindCopies(stored) ?? copiesOf.GetOrCreateValue(stored);
			copies.RemoveAll(copy => copy == null);

			foreach (TypedTextAsset copy in copies)
				if (copy.GetType() == typeof(T))
					return (T)copy;

			T created = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
			Construct(created, stored.GetData<byte>());
			created.name = stored.name;

			copies.Add(created);
			sourceOf.Add(created, stored);

			return created;
		}

		/// <summary>What a field keeps for a value: the asset it was read from, or the value itself when it came from no asset.</summary>
		static public TextAsset Store(TextAsset value)
		{
			if (value is null)
				return null;

			return sourceOf.TryGetValue(value, out TextAsset source)
				&& source != null
				? source
				: value;
		}

		static internal IReadOnlyList<TypedTextAsset> CopiesOf(TextAsset source)
		{
			return FindCopies(source) ?? (IReadOnlyList<TypedTextAsset>)Array.Empty<TypedTextAsset>();
		}

		/// <summary>The copies made of an asset. A reimport gives the asset a second managed object while fields keep the first, so one not seen before is matched by Unity's equality and shares the list.</summary>
		static List<TypedTextAsset> FindCopies(TextAsset source)
		{
			if (copiesOf.TryGetValue(source, out List<TypedTextAsset> copies))
				return copies;

			foreach (KeyValuePair<TextAsset, List<TypedTextAsset>> known in copiesOf)
				if (known.Key == source)
				{
					copiesOf.Add(source, known.Value);
					return known.Value;
				}

			return null;
		}

		/// <summary>Runs TextAsset's own constructor on an instance made without one. C# can't express that call, so CodeGen writes the body.</summary>
		static void Construct(
			TextAsset asset,
			ReadOnlySpan<byte> bytes)
		{
			throw new NotSupportedException("hoZer's Utilities was compiled without its CodeGen assembly.");
		}
	};
};
