using System;


namespace hoZer
{
	/// <summary>Overrides where <c>&lt;New&gt;</c> writes a machine's state scripts; the default is a "States" folder beside its own script.</summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = true)]
	sealed public class StateScriptFolderAttribute : Attribute
	{
		/// <summary>Project-relative folder, e.g. "Assets/States".</summary>
		public string Folder { get; }

		public StateScriptFolderAttribute(string folder) => Folder = folder;
	};
};
