using System;
using UnityEngine;


namespace hoZer
{
	/// <summary>
	/// Derive from this for a field type that holds one kind of text file: <c>[Serializable, TextAssetFolder("Text/Dialogues")] public sealed class DialogueAsset : TypedTextAsset { };</c>
	/// Unity only ever loads a .txt as a plain TextAsset, so the package's CodeGen stores such fields as TextAsset and converts them where they are read and written.
	/// </summary>
	[Serializable]
	public class TypedTextAsset : TextAsset { };
};
