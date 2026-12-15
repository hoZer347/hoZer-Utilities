using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	/// <summary>Keeps a <see cref="GlobalShaderSettings"/> list in step with the includes it reads.</summary>
	static public class GlobalShaderSettingsSync
	{
		const string SearchFilter = "t:" + nameof(GlobalShaderSettings);

		/// <summary>A new list in parsed order. A global whose name, type and components match one in <paramref name="current"/> keeps its value; its default always comes from <paramref name="parsed"/>.</summary>
		static public List<ShaderGlobal> Reconcile(
			IReadOnlyList<ShaderGlobal> current,
			IReadOnlyList<ShaderGlobal> parsed)
		{
			List<ShaderGlobal> result = new(parsed.Count);

			foreach (ShaderGlobal global in parsed)
			{
				ShaderGlobal fresh = new(
					global.Name,
					global.Type,
					global.Components,
					global.Default);

				ShaderGlobal kept = current.FirstOrDefault(old => Matches(old, global));

				if (kept != null)
					fresh.Value = kept.Value;

				result.Add(fresh);
			};

			return result;
		}

		/// <summary>Reads every source, rebuilds the globals and pushes them. Saves the asset and returns true when the globals changed.</summary>
		static public bool Refresh(GlobalShaderSettings settings)
		{
			List<ShaderGlobal>               parsed      = new();
			string                           projectRoot = Directory.GetParent(Application.dataPath).FullName;
			Dictionary<string, List<string>> index       = null;

			foreach (Object source in settings.Sources)
			{
				string path = source != null ? AssetDatabase.GetAssetPath(source) : null;

				if (string.IsNullOrEmpty(path))
					continue;

				string text = File.ReadAllText(Path.GetFullPath(path));

				if (ShaderIncludeIndex.ParseIncludes(text).Count > 0)
					index ??= ShaderIncludeIndex.Scan(projectRoot);

				IEnumerable<string> includes = index == null
					? null
					: ShaderIncludeIndex.IncludedFiles(projectRoot, path, index)
						.Select(file => File.ReadAllText(Path.Combine(projectRoot, file)));

				foreach (ShaderGlobal global in ShaderGlobalParser.Parse(text, includes))
					if (parsed.All(existing => existing.Name != global.Name))
						parsed.Add(global);
			};

			List<ShaderGlobal> reconciled = Reconcile(settings.Globals, parsed);
			bool               changed    = !Same(settings.Globals, reconciled);

			if (changed)
			{
				settings.SetGlobals(reconciled);

				EditorUtility.SetDirty(settings);
				AssetDatabase.SaveAssetIfDirty(settings);
			};

			settings.Apply();

			return changed;
		}

		/// <summary>Every settings asset in the project.</summary>
		static public GlobalShaderSettings[] All()
		{
			return AssetDatabase.FindAssets(SearchFilter)
				.Select(AssetDatabase.GUIDToAssetPath)
				.Select(AssetDatabase.LoadAssetAtPath<GlobalShaderSettings>)
				.Where(settings => settings != null)
				.ToArray();
		}

		static bool Matches(
			ShaderGlobal a,
			ShaderGlobal b)
		{
			return a.Name == b.Name
			       && a.Type == b.Type
			       && a.Components == b.Components;
		}

		static bool Same(
			IReadOnlyList<ShaderGlobal> a,
			IReadOnlyList<ShaderGlobal> b)
		{
			return a.Count == b.Count
			       && a.Zip(b, (x, y) => Matches(x, y)
			                             && x.Default == y.Default
			                             && x.Value == y.Value).All(same => same);
		}
	};

	/// <summary>Refreshes the settings assets after a domain reload, and when an include or the asset itself is imported.</summary>
	[InitializeOnLoad]
	sealed class GlobalShaderSettingsWatch : AssetPostprocessor
	{
		static GlobalShaderSettingsWatch()
		{
			EditorApplication.delayCall += RefreshAll;
		}

		static void RefreshAll()
		{
			foreach (GlobalShaderSettings settings in GlobalShaderSettingsSync.All())
				GlobalShaderSettingsSync.Refresh(settings);
		}

		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] moved,
			string[] movedFrom,
			bool didDomainReload)
		{
			if (imported.Length == 0
			    && moved.Length == 0
			    && deleted.Length == 0)
				return;

			HashSet<string> changedPaths   = new(imported.Concat(moved));
			bool            includeChanged = changedPaths.Concat(deleted).Concat(movedFrom).Any(ShaderIncludeIndex.IsIncludeFile);

			foreach (GlobalShaderSettings settings in GlobalShaderSettingsSync.All())
			{
				if (includeChanged
				    || changedPaths.Contains(AssetDatabase.GetAssetPath(settings))
				    || settings.Sources.Any(source => source == null
				                                      || changedPaths.Contains(AssetDatabase.GetAssetPath(source))))
					GlobalShaderSettingsSync.Refresh(settings);
			};
		}
	};
};
