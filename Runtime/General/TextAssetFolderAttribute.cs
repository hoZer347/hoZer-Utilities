using System;


namespace hoZer
{
	/// <summary>Keeps the picker of a <see cref="TypedTextAsset"/> field to the text files under one folder.</summary>
	[AttributeUsage(AttributeTargets.Class)]
	sealed public class TextAssetFolderAttribute : System.Attribute
	{
		public string Folder { get; }

		public TextAssetFolderAttribute(string folder) => Folder = folder;
	};
};
