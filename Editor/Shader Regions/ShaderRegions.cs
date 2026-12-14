using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>
	/// Lets a .shader use #pragma region and #pragma endregion without a warning.
	/// Unity's shader compiler has a fixed list of pragmas and warns on any other, so a shader that holds
	/// region pragmas is compiled again from its source with those lines commented out.
	/// </summary>
	static public class ShaderRegions
	{
		const string ShaderExtension = ".shader";
		const string ShaderFilter    = "t:Shader";
		const string RegionPattern   = @"^([ \t]*)(#[ \t]*pragma[ \t]+(?:end)?region\b)";
		const string CommentedOut    = "$1//$2";
		const char   LineEnd         = '\n';
		const int    FirstLine       = 1;

		static readonly Regex RegionRegex = new(RegionPattern, RegexOptions.Multiline);

		/// <summary>True when the path is a .shader file.</summary>
		static public bool IsShaderFile(string path)
		{
			return path.EndsWith(ShaderExtension, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>The source with every region pragma commented out, line for line.</summary>
		static public string Neutralise(string source)
		{
			return RegionRegex.Replace(source, CommentedOut);
		}

		/// <summary>The numbers of the lines that hold a region pragma, counted from one.</summary>
		static public HashSet<int> RegionLines(string source)
		{
			HashSet<int> lines   = new();
			int          line    = FirstLine;
			int          counted = 0;

			foreach (Match match in RegionRegex.Matches(source))
			{
				for (; counted < match.Index; counted++)
					if (source[counted] == LineEnd)
						line++;

				lines.Add(line);
			};

			return lines;
		}

		/// <summary>Compiles the shader again without its region pragmas when Unity has warned on one. True when it did.</summary>
		static public bool Apply(string assetPath)
		{
			string file = FileUtil.GetPhysicalPath(assetPath);

			if (!File.Exists(file))
				return false;

			string       source = File.ReadAllText(file);
			HashSet<int> lines  = RegionLines(source);

			if (lines.Count == 0)
				return false;

			Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(assetPath);

			if (shader == null
			    || !ShaderUtil.GetShaderMessages(shader).Any(message => lines.Contains(message.line)))
				return false;

			ShaderUtil.UpdateShaderAsset(shader, Neutralise(source));

			return true;
		}

		/// <summary>Applies to every shader in the project. A shader loaded from the import cache still carries the warnings of its import.</summary>
		static public void ApplyAll()
		{
			foreach (string guid in AssetDatabase.FindAssets(ShaderFilter))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);

				if (IsShaderFile(path))
					Apply(path);
			};
		}
	};
};
