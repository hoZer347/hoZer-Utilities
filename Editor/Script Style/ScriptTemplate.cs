using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;


namespace hoZer
{
	/// <summary>Fills a script template's macros the way Unity's Create menu does, so a created file can be traced back to its template.</summary>
	public static class ScriptTemplate
	{
		const string NoTrim          = "#NOTRIM#";
		const string Name            = "#NAME#";
		const string ScriptName      = "#SCRIPTNAME#";
		const string ScriptNameLower = "#SCRIPTNAME_LOWER#";
		const string NamespaceBegin  = "#ROOTNAMESPACEBEGIN#";
		const string NamespaceEnd    = "#ROOTNAMESPACEEND#";
		const string LowerPrefix     = "my";
		const string WindowsNewline  = "\r\n";
		const string UnixNewline     = "\n";
		const string TemplateSuffix  = ".txt";

		static readonly string[] Newlines = { WindowsNewline, "\r", UnixNewline };

		public static string Expand(
			string template,
			string assetPath,
			string rootNamespace)
		{
			string baseName   = Path.GetFileNameWithoutExtension(assetPath);
			string scriptName = baseName.Replace(" ", string.Empty);

			string content = template
				.Replace(NoTrim, string.Empty)
				.Replace(Name, baseName)
				.Replace(ScriptName, scriptName);

			content = Namespace(content, rootNamespace);

			return scriptName.Length == 0 ? content : content.Replace(ScriptNameLower, LowerName(scriptName));
		}

		/// <summary>The extension a template file creates: ".cs" for "...-NewBehaviour.cs.txt".</summary>
		public static string TargetExtension(string templateFile)
		{
			string name = Path.GetFileName(templateFile);

			return name.EndsWith(TemplateSuffix, StringComparison.OrdinalIgnoreCase)
				? Path.GetExtension(name.Substring(0, name.Length - TemplateSuffix.Length))
				: string.Empty;
		}

		static string LowerName(string scriptName)
		{
			return char.IsUpper(scriptName, 0)
				? char.ToLower(scriptName[0]) + scriptName.Substring(1)
				: LowerPrefix + char.ToUpper(scriptName[0]) + scriptName.Substring(1);
		}

		// Wraps the lines between the tags in the namespace, indented by whatever precedes the begin tag, or drops the tags.
		static string Namespace(
			string content,
			string rootNamespace)
		{
			if (!content.Contains(NamespaceBegin)
			    || !content.Contains(NamespaceEnd))
				return content;

			if (string.IsNullOrEmpty(rootNamespace))
			{
				content = Regex.Replace(content, $"((\\r\\n)|\\n)?[ \\t]*{NamespaceBegin}[ \\t]*", string.Empty);

				return Regex.Replace(content, $"((\\r\\n)|\\n)?[ \\t]*{NamespaceEnd}[ \\t]*", string.Empty);
			}

			string       newline = content.Contains(WindowsNewline) ? WindowsNewline : UnixNewline;
			List<string> lines   = new(content.Split(Newlines, StringSplitOptions.None));
			int          begin   = lines.FindIndex(l => l.Contains(NamespaceBegin));
			string       indent  = lines[begin].Substring(0, lines[begin].IndexOf(NamespaceBegin, StringComparison.Ordinal));

			lines[begin] = $"namespace {rootNamespace}";
			lines.Insert(begin + 1, "{");

			for (int i = begin + 2; i < lines.Count; i++)
			{
				if (string.IsNullOrWhiteSpace(lines[i]))
					continue;

				if (lines[i].Contains(NamespaceEnd))
				{
					lines[i] = "}";

					break;
				}

				lines[i] = indent + lines[i];
			}

			return string.Join(newline, lines);
		}
	};
};
