#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace hoZer
{
	/// <summary>
	/// Auto-toggles the <c>FISHNET_PRESENT</c> scripting define based on whether the
	/// FishNet runtime is actually present in the project. Any utility that depends on
	/// FishNet (currently <see cref="hoZer.NetStateMachine"/>) is wrapped in
	/// <c>#if FISHNET_PRESENT</c>, so the package compiles cleanly whether or not
	/// FishNet is installed. Install FishNet and the networked types light up on the
	/// next domain reload; remove it and they compile out, with no manual define editing.
	/// </summary>
	[InitializeOnLoad]
	static class FishNetDefine
	{
		const string Define = "FISHNET_PRESENT";

		static FishNetDefine()
		{
			SetDefine(FishNetIsPresent());
		}

		// A concrete FishNet type, present only when the FishNet runtime assembly is loaded.
		static bool FishNetIsPresent()
		{
			foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
			{
				if (asm.GetType("FishNet.Object.NetworkBehaviour", throwOnError: false) != null)
					return true;
			}
			return false;
		}

		static void SetDefine(bool enabled)
		{
			var target = NamedBuildTarget.FromBuildTargetGroup(
				EditorUserBuildSettings.selectedBuildTargetGroup);

			var defines = new List<string>(
				PlayerSettings.GetScriptingDefineSymbols(target)
					.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));

			bool has = defines.Contains(Define);
			if (enabled == has)
				return; // already in the desired state

			if (enabled)
				defines.Add(Define);
			else
				defines.Remove(Define);

			PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
		}
	};
};
#endif
