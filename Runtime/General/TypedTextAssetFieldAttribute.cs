using System;
using UnityEngine;


namespace hoZer
{
	/// <summary>Put by CodeGen on each <see cref="TypedTextAsset"/> field it stores as a TextAsset, to keep the declared type for the Inspector.</summary>
	[AttributeUsage(AttributeTargets.Field)]
	sealed public class TypedTextAssetFieldAttribute : PropertyAttribute
	{
		public Type Kind { get; }

		public TypedTextAssetFieldAttribute(Type kind) => Kind = kind;
	};
};
