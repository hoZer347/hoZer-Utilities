using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;


namespace hoZer
{
	/// <summary>Finds the include files in a project and reads which of them a shader asks for by bare name.</summary>
	static public class ShaderIncludeIndex
	{
		const string AssetsFolder       = "Assets";
		const string AssetsPrefix       = AssetsFolder + "/";
		const string BuiltInFolder      = "Resources/CGIncludes";
		const string AllFiles           = "*";
		const string IncludeGroup       = "include";
		const string AmbiguousFormat    = "#error Shader include \"{0}\" is ambiguous: {1}\n";
		const string RedirectFormat     = "#include \"{0}\"\n";
		const string PathSeparator      = ", ";
		const string StubIncludePattern = "^#include \"" + AssetsPrefix + "[^\"\\r\\n]+\"\\n$";
		const string StubErrorPattern   = "^#error Shader include \"[^\"\\r\\n]+\" is ambiguous: [^\\r\\n]+\\n$";
		const string IncludePattern     = "^[ \\t]*#[ \\t]*include(?:_with_pragmas)?[ \\t]*\"(?<" + IncludeGroup + ">[^\"\\r\\n]+)\"";
		const char   ForwardSlash       = '/';
		const char   BackSlash          = '\\';

		static readonly string[] IncludeExtensions = { ".cginc", ".hlsl", ".glslinc" };
		static readonly string[] ShaderExtensions  = { ".shader", ".compute", ".raytrace" };

		static readonly Lazy<HashSet<string>> BuiltIn = new(ReadBuiltInNames);

		static readonly Regex StubIncludeRegex = new(StubIncludePattern);
		static readonly Regex StubErrorRegex   = new(StubErrorPattern);
		static readonly Regex IncludeRegex     = new(IncludePattern, RegexOptions.Multiline);

		/// <summary>True when <paramref name="path"/> has an include extension (.cginc, .hlsl, .glslinc).</summary>
		static public bool IsIncludeFile(string path)
		{
			return HasExtension(path, IncludeExtensions);
		}

		/// <summary>True when <paramref name="path"/> has a shader extension (.shader, .compute, .raytrace).</summary>
		static public bool IsShaderFile(string path)
		{
			return HasExtension(path, ShaderExtensions);
		}

		/// <summary>Every include file under the project's Assets folder: file name to the sorted project relative paths that carry it.</summary>
		static public Dictionary<string, List<string>> Scan(string projectRoot)
		{
			Dictionary<string, List<string>> index = new(StringComparer.OrdinalIgnoreCase);
			string                           assets = Path.Combine(projectRoot, AssetsFolder);

			if (!Directory.Exists(assets))
				return index;

			foreach (string file in Directory.EnumerateFiles(assets, AllFiles, SearchOption.AllDirectories))
			{
				if (!IsIncludeFile(file))
					continue;

				string name = Path.GetFileName(file);

				if (!index.TryGetValue(name, out List<string> paths))
				{
					paths = new List<string>();
					index.Add(name, paths);
				};

				paths.Add(ProjectRelative(projectRoot, file));
			};

			foreach (List<string> paths in index.Values)
				paths.Sort(StringComparer.Ordinal);

			return index;
		}

		/// <summary>The targets of every <c>#include "x"</c> and <c>#include_with_pragmas "x"</c> line in <paramref name="source"/>.</summary>
		static public IReadOnlyList<string> ParseIncludes(string source)
		{
			return IncludeRegex.Matches(source)
				.Select(match => match.Groups[IncludeGroup].Value)
				.ToList();
		}

		/// <summary>True when <paramref name="include"/> is a file name with no folder.</summary>
		static public bool IsBare(string include)
		{
			return include.IndexOf(ForwardSlash) < 0
			       && include.IndexOf(BackSlash) < 0;
		}

		/// <summary>The text of the stub that stands in for an include file name: a redirect to its only path, or an error naming every path when there are two or more.</summary>
		static public string StubContent(IReadOnlyList<string> paths)
		{
			if (paths.Count == 1)
				return string.Format(RedirectFormat, paths[0]);

			return string.Format(
				AmbiguousFormat,
				Path.GetFileName(paths[0]),
				string.Join(PathSeparator, paths));
		}

		/// <summary>True only for text <see cref="StubContent"/> can produce.</summary>
		static public bool IsStub(string content)
		{
			return StubIncludeRegex.IsMatch(content)
			       || StubErrorRegex.IsMatch(content);
		}

		/// <summary>Every bare include name met in the shader at <paramref name="assetPath"/> and in the project files it includes, whether or not the name resolves.</summary>
		static public HashSet<string> BareNamesUsed(
			string projectRoot,
			string assetPath,
			Dictionary<string, List<string>> index)
		{
			HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);

			Walk(
				projectRoot,
				assetPath,
				index,
				names);

			return names;
		}

		/// <summary>The project relative path of every project file the include or shader at <paramref name="assetPath"/> includes, directly or through another, each once and after the files it includes.</summary>
		static public List<string> IncludedFiles(
			string projectRoot,
			string assetPath,
			Dictionary<string, List<string>> index)
		{
			List<string> files = Walk(
				projectRoot,
				assetPath,
				index,
				new HashSet<string>(StringComparer.OrdinalIgnoreCase));

			if (files.Count > 0)
				files.RemoveAt(files.Count - 1);

			return files;
		}

		/// <summary>The file names in Unity's own CGIncludes folder, read once per domain. Callers must not change the set.</summary>
		static public HashSet<string> BuiltInNames()
		{
			return BuiltIn.Value;
		}

		static HashSet<string> ReadBuiltInNames()
		{
			HashSet<string> names  = new(StringComparer.OrdinalIgnoreCase);
			string          folder = Path.Combine(EditorApplication.applicationContentsPath, BuiltInFolder);

			if (!Directory.Exists(folder))
				return names;

			foreach (string file in Directory.EnumerateFiles(folder, AllFiles, SearchOption.AllDirectories))
				names.Add(Path.GetFileName(file));

			return names;
		}

		static List<string> Walk(
			string projectRoot,
			string assetPath,
			Dictionary<string, List<string>> index,
			HashSet<string> names)
		{
			List<string> files = new();

			Visit(
				projectRoot,
				ProjectRelative(projectRoot, Path.Combine(projectRoot, assetPath)),
				index,
				names,
				new HashSet<string>(StringComparer.OrdinalIgnoreCase),
				files);

			return files;
		}

		static void Visit(
			string projectRoot,
			string relativePath,
			Dictionary<string, List<string>> index,
			HashSet<string> names,
			HashSet<string> visited,
			List<string> files)
		{
			string fullPath = Path.Combine(projectRoot, relativePath);

			if (!visited.Add(relativePath)
			    || !File.Exists(fullPath))
				return;

			string folder = Path.GetDirectoryName(fullPath);

			foreach (string include in ParseIncludes(File.ReadAllText(fullPath)))
			{
				string target = IsBare(include)
					? ResolveBare(projectRoot, folder, include, index, names)
					: ResolvePath(projectRoot, folder, include);

				if (target != null)
					Visit(
						projectRoot,
						target,
						index,
						names,
						visited,
						files);
			};

			files.Add(relativePath);
		}

		static string ResolveBare(
			string projectRoot,
			string folder,
			string include,
			Dictionary<string, List<string>> index,
			HashSet<string> names)
		{
			names.Add(include);

			string sibling = Path.Combine(folder, include);

			if (File.Exists(sibling))
				return UnderAssets(projectRoot, sibling);

			if (index.TryGetValue(include, out List<string> paths)
			    && paths.Count == 1)
				return paths[0];

			return null;
		}

		static string ResolvePath(
			string projectRoot,
			string folder,
			string include)
		{
			string relative = Path.Combine(folder, include);

			if (File.Exists(relative))
				return UnderAssets(projectRoot, relative);

			return UnderAssets(projectRoot, Path.Combine(projectRoot, include));
		}

		static string UnderAssets(
			string projectRoot,
			string file)
		{
			if (!File.Exists(file))
				return null;

			string relative = ProjectRelative(projectRoot, file);

			return relative.StartsWith(AssetsPrefix, StringComparison.OrdinalIgnoreCase) ? relative : null;
		}

		static string ProjectRelative(
			string projectRoot,
			string file)
		{
			return Path.GetRelativePath(projectRoot, file).Replace(BackSlash, ForwardSlash);
		}

		static bool HasExtension(
			string path,
			string[] extensions)
		{
			string extension = Path.GetExtension(path);

			return extensions.Any(candidate => string.Equals(candidate, extension, StringComparison.OrdinalIgnoreCase));
		}
	};
};
