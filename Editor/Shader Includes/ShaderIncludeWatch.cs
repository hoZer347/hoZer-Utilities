using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Keeps the bare include stubs in step with the project, and makes a shader reimport when an include it names by bare name changes.</summary>
	[InitializeOnLoad]
	sealed class ShaderIncludeWatch : AssetPostprocessor
	{
		const uint Version = 1;

		static ShaderIncludeWatch()
		{
			EditorApplication.delayCall += SyncAndRefresh;
		}

		public override uint GetVersion()
		{
			return Version;
		}

		static string ProjectRoot()
		{
			return Directory.GetParent(Application.dataPath).FullName;
		}

		static void SyncAndRefresh()
		{
			if (ShaderIncludeStubs.Sync(ProjectRoot()))
				AssetDatabase.Refresh();
		}

		void OnPreprocessAsset()
		{
			if (!ShaderIncludeIndex.IsShaderFile(assetPath))
				return;

			string                projectRoot = ProjectRoot();
			IReadOnlyList<string> includes    = ShaderIncludeIndex.ParseIncludes(File.ReadAllText(Path.Combine(projectRoot, assetPath)));

			if (!includes.Any(ShaderIncludeIndex.IsBare))
				return;

			HashSet<string> builtIn = ShaderIncludeIndex.BuiltInNames();

			if (includes.All(include => !ShaderIncludeIndex.IsBare(include)
			                            || builtIn.Contains(include)))
				return;

			Dictionary<string, List<string>> index = ShaderIncludeIndex.Scan(projectRoot);
			List<string>                     names = ShaderIncludeIndex.BareNamesUsed(
					projectRoot,
					assetPath,
					index)
				.Where(name => !builtIn.Contains(name))
				.ToList();

			ShaderIncludeStubs.EnsureStubs(
				projectRoot,
				names,
				index);

			foreach (string name in names)
				context.DependsOnCustomDependency(ShaderIncludeStubs.DependencyName(name));
		}

		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] moved,
			string[] movedFrom,
			bool didDomainReload)
		{
			if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(ShaderIncludeIndex.IsIncludeFile))
				SyncAndRefresh();
		}
	};
};
