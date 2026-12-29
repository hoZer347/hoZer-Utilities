using System;
using UnityEngine;


namespace hoZer
{
	[Serializable, TextAssetFolder("Text/Dialogues")]
	public sealed class DialogueTestAsset : TypedTextAsset { };

	[Serializable, TextAssetFolder("Text/Descriptions")]
	public sealed class DescriptionTestAsset : TypedTextAsset { };

	[Serializable]
	public struct TypedTextPair
	{
		public DialogueTestAsset Dialogue;
		public DescriptionTestAsset Description;
	};

	sealed public class TypedTextAssetHolder : MonoBehaviour
	{
		[SerializeField] public DialogueTestAsset Dialogue;
		[SerializeField] DescriptionTestAsset description;

		public TypedTextPair Pair;
		public TypedTextAsset Any;
		[field: SerializeField] public DialogueTestAsset Property { get; set; }

		[NonSerialized] public DialogueTestAsset Unserialized;

		public DescriptionTestAsset Description
		{
			get => description;
			set => description = value;
		}

		public string DialogueText => Dialogue?.text;

		public DialogueTestAsset DialogueOr(DialogueTestAsset other)
		{
			return Dialogue != null
				? Dialogue
				: other;
		}

		public TextAsset DialogueFromClosure()
		{
			DialogueTestAsset held = Dialogue;
			Func<TextAsset> read = () => held;
			held = held == null ? null : Dialogue;

			return read();
		}
	};
};
