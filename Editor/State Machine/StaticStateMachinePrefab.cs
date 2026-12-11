using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	/// <summary>The <c>Resources/StaticStateMachine</c> host prefab: where it is created, and every copy <c>Resources.Load</c> could pick.</summary>
	static public class StaticStateMachinePrefab
	{
		#region Lookup

		const string AssetsRoot      = "Assets";
		const string ResourcesFolder = "Resources";
		const string Extension       = ".prefab";
		const string SearchFilter    = StaticStateMachine.ResourcePath + " t:GameObject";
		const int    DuplicateCount  = 2;

		/// <summary>Every asset that loads as <c>Resources/StaticStateMachine</c>, in Assets or a package.</summary>
		static public string[] All()
		{
			return AssetDatabase.FindAssets(SearchFilter)
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(IsHostPath)
				.Distinct()
				.OrderBy(path => path, StringComparer.Ordinal)
				.ToArray();
		}

		/// <summary>The warning for <paramref name="paths"/>, or null when there is at most one.</summary>
		static public string DuplicateWarning(string[] paths)
		{
			return paths.Length < DuplicateCount
				? null
				: $"{paths.Length} prefabs load as {ResourcesFolder}/{StaticStateMachine.ResourcePath} and Resources.Load picks one of them arbitrarily. Keep one:\n{string.Join("\n", paths)}";
		}

		internal static bool IsHostPath(string path)
		{
			return Path.GetFileNameWithoutExtension(path) == StaticStateMachine.ResourcePath
			       && Path.GetFileName(Path.GetDirectoryName(path)) == ResourcesFolder;
		}

		#endregion

		#region Creation

		/// <summary>Saves a new host prefab into a Resources folder in the selected Project folder, or in Assets when the selection is outside it, then pings it.</summary>
		static public GameObject Create()
		{
			GameObject prefab = Create(TargetFolder());

			EditorPing.Asset(prefab);

			return prefab;
		}

		/// <summary>The selected Project folder, or the selected asset's folder, when it is under Assets; Assets otherwise, since a package folder is read-only once installed.</summary>
		static public string TargetFolder()
		{
			string path = AssetDatabase.GetAssetPath(Selection.activeObject);

			if (!string.IsNullOrEmpty(path)
			    && !AssetDatabase.IsValidFolder(path))
				path = Path.GetDirectoryName(path).Replace('\\', '/');

			return IsInAssets(path) ? path : AssetsRoot;
		}

		internal static GameObject Create(string folder)
		{
			string[] existing = All();

			if (existing.Length > 0)
				throw new InvalidOperationException($"{ResourcesFolder}/{StaticStateMachine.ResourcePath} already exists at {existing[0]}.");

			if (!IsInAssets(folder))
				throw new ArgumentException($"{folder} is not under {AssetsRoot}.", nameof(folder));

			GameObject host = new(StaticStateMachine.ResourcePath);

			host.AddComponent<StaticStateMachine>();

			try
			{
				return PrefabUtility.SaveAsPrefabAsset(
					host,
					$"{EnsureResources(folder)}/{StaticStateMachine.ResourcePath}{Extension}");
			}
			finally
			{
				Object.DestroyImmediate(host);
			};
		}

		static bool IsInAssets(string path)
		{
			return path == AssetsRoot
			       || (path?.StartsWith($"{AssetsRoot}/", StringComparison.Ordinal) ?? false);
		}

		static string EnsureResources(string folder)
		{
			if (Path.GetFileName(folder) == ResourcesFolder)
				return folder;

			string resources = $"{folder}/{ResourcesFolder}";

			if (!AssetDatabase.IsValidFolder(resources))
				AssetDatabase.CreateFolder(folder, ResourcesFolder);

			return resources;
		}

		#endregion

		#region Duplicate Warning

		const string WarnedKey = "hoZer.StaticStateMachinePrefab.warned";
		const char   KeyJoin   = '|';

		/// <summary>Logs <see cref="DuplicateWarning"/> once per session for each set of duplicates.</summary>
		internal static void WarnIfDuplicated()
		{
			string[] paths   = All();
			string   warning = DuplicateWarning(paths);

			if (warning == null)
			{
				SessionState.EraseString(WarnedKey);

				return;
			};

			string key = string.Join(KeyJoin, paths);

			if (SessionState.GetString(WarnedKey, string.Empty) == key)
				return;

			SessionState.SetString(WarnedKey, key);

			Debug.LogWarning(warning, AssetDatabase.LoadAssetAtPath<Object>(paths[0]));
		}

		internal static void ForgetWarning() => SessionState.EraseString(WarnedKey);

		#endregion
	};

	/// <summary>Checks for duplicate host prefabs after a domain reload and whenever one is imported, moved or deleted.</summary>
	sealed class StaticStateMachinePrefabCheck : AssetPostprocessor
	{
		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] moved,
			string[] movedFrom,
			bool didDomainReload)
		{
			if (didDomainReload
			    || imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(StaticStateMachinePrefab.IsHostPath))
				StaticStateMachinePrefab.WarnIfDuplicated();
		}
	};
};
