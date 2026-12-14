using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Applies <see cref="ShaderRegions"/> when the editor loads, after every asset refresh and whenever Unity warns on a region pragma.</summary>
	[InitializeOnLoad]
	sealed class ShaderRegionWatch : AssetPostprocessor
	{
		const string WarningPattern = @"Unrecognized #pragma directive: (?:end)?region\b";

		static readonly Regex WarningRegex = new(WarningPattern);

		static ShaderRegionWatch()
		{
			Application.logMessageReceived += OnLog;
			Schedule();
		}

		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] moved,
			string[] movedFrom,
			bool didDomainReload)
		{
			Schedule();
		}

		static void OnLog(
			string message,
			string stackTrace,
			LogType type)
		{
			if (type == LogType.Warning
			    && WarningRegex.IsMatch(message))
				Schedule();
		}

		// Unity loads a shader from its import result at a time of its own, undoing a change made before then.
		static void Schedule()
		{
			EditorApplication.delayCall -= ShaderRegions.ApplyAll;
			EditorApplication.delayCall += ShaderRegions.ApplyAll;
		}
	};
};
