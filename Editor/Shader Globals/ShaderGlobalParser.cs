using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;


namespace hoZer
{
	/// <summary>Reads the global uniforms out of the text of a .cginc or .hlsl include.</summary>
	static public class ShaderGlobalParser
	{
		const int MaxComponents = 4;

		const string DeclarationPattern = @"^(uniform\s+)?(float|half|fixed|int|uint|bool)([234])?\s+(.+)$";
		const string DeclaratorPattern  = @"^([A-Za-z_]\w*)\s*(=\s*(.+))?$";
		const string ExcludedPattern    = @"\b(static|const|groupshared)\b";
		const string ConstructorPattern = @"^(float|half|fixed|int|uint|bool)[234]?\s*\((.*)\)$";
		const string ConstantBufferName = @"^cbuffer\s+\w+(\s*:\s*register\s*\([^)]*\))?$";
		const string BufferMacroPattern = @"CBUFFER_START\s*\([^)]*\)|CBUFFER_END";

		static readonly Regex Declaration    = new(DeclarationPattern, RegexOptions.Compiled);
		static readonly Regex Declarator     = new(DeclaratorPattern, RegexOptions.Compiled);
		static readonly Regex Excluded       = new(ExcludedPattern, RegexOptions.Compiled);
		static readonly Regex Constructor    = new(ConstructorPattern, RegexOptions.Compiled);
		static readonly Regex ConstantBuffer = new(ConstantBufferName, RegexOptions.Compiled);
		static readonly Regex BufferMacro    = new(BufferMacroPattern, RegexOptions.Compiled);
		static readonly Regex Whitespace     = new(@"\s+", RegexOptions.Compiled);

		/// <summary>Every global in <paramref name="source"/>, in file order. A name declared twice keeps the first. Macros defined in <paramref name="includes"/>, the text of every file <paramref name="source"/> includes, are expanded too.</summary>
		static public List<ShaderGlobal> Parse(
			string source,
			IEnumerable<string> includes = null)
		{
			List<ShaderGlobal> globals = new();

			if (string.IsNullOrEmpty(source))
				return globals;

			ShaderMacros macros = new();

			if (includes != null)
				foreach (string include in includes)
					Directives(Comments(include), macros);

			string code = macros.Expand(Directives(Comments(source), macros));

			foreach (string statement in Statements(BufferMacro.Replace(code, ";")))
				foreach (ShaderGlobal global in ParseStatement(statement))
					if (globals.All(existing => existing.Name != global.Name))
						globals.Add(global);

			return globals;
		}

		#region Text

		static string Comments(string source)
		{
			StringBuilder text = new(source.Length);
			int           i    = 0;

			while (i < source.Length)
			{
				if (source[i] == '/'
				    && i + 1 < source.Length
				    && source[i + 1] == '/')
				{
					while (i < source.Length
					       && source[i] != '\n')
						i++;
				}
				else if (source[i] == '/'
				         && i + 1 < source.Length
				         && source[i + 1] == '*')
				{
					int end = source.IndexOf("*/", i + 2, System.StringComparison.Ordinal);

					i = end < 0 ? source.Length : end + 2;

					text.Append(' ');
				}
				else
					text.Append(source[i++]);
			};

			return text.ToString();
		}

		static string Directives(
			string source,
			ShaderMacros macros)
		{
			StringBuilder text      = new(source.Length);
			StringBuilder directive = new();

			foreach (string line in source.Split('\n'))
			{
				string trimmed = line.TrimEnd('\r').TrimEnd();

				if (directive.Length == 0
				    && !trimmed.TrimStart().StartsWith('#'))
				{
					text.Append(trimmed).Append('\n');

					continue;
				};

				bool continues = trimmed.EndsWith('\\');

				directive.Append(continues ? trimmed[..^1] : trimmed).Append(' ');

				if (continues)
					continue;

				macros.Add(directive.ToString());
				directive.Clear();
			};

			return text.ToString();
		}

		static IEnumerable<string> Statements(string text)
		{
			StringBuilder buffer      = new();
			int           opaqueDepth = 0;
			int           bufferDepth = 0;

			for (int i = 0; i < text.Length; i++)
			{
				char c = text[i];

				if (opaqueDepth > 0)
				{
					if (c == '{')
						opaqueDepth++;
					else if (c == '}'
					         && --opaqueDepth == 0)
						buffer.Clear();

					continue;
				};

				if (c == '{')
				{
					string pending = buffer.ToString().Trim();

					if (pending.EndsWith('='))
					{
						int end = Closing(text, i);

						buffer.Append(text, i, end - i + 1);

						i = end;
					}
					else if (ConstantBuffer.IsMatch(Normalise(pending)))
					{
						bufferDepth++;
						buffer.Clear();
					}
					else
					{
						opaqueDepth++;
						buffer.Clear();
					};
				}
				else if (c == '}')
				{
					if (bufferDepth > 0)
						bufferDepth--;

					buffer.Clear();
				}
				else if (c == ';')
				{
					yield return buffer.ToString();

					buffer.Clear();
				}
				else
					buffer.Append(c);
			};
		}

		static int Closing(
			string text,
			int open)
		{
			int depth = 0;

			for (int i = open; i < text.Length; i++)
			{
				if (text[i] == '{')
					depth++;
				else if (text[i] == '}'
				         && --depth == 0)
					return i;
			};

			return text.Length - 1;
		}

		static string Normalise(string text) => Whitespace.Replace(text, " ").Trim();

		#endregion

		#region Declarations

		static IEnumerable<ShaderGlobal> ParseStatement(string statement)
		{
			string normalised = Normalise(statement);

			if (Excluded.IsMatch(normalised)
			    || normalised.Contains('['))
				yield break;

			Match declaration = Declaration.Match(normalised);

			if (!declaration.Success)
				yield break;

			string baseType   = declaration.Groups[2].Value;
			int    components = declaration.Groups[3].Success ? int.Parse(declaration.Groups[3].Value) : 1;

			ShaderGlobalType type = components > 1
				? ShaderGlobalType.Vector
				: baseType is "int" or "uint" or "bool"
					? ShaderGlobalType.Integer
					: ShaderGlobalType.Float;

			foreach (string declarator in TopLevel(declaration.Groups[4].Value, ','))
			{
				Match match = Declarator.Match(declarator.Trim());

				if (!match.Success)
					yield break;

				yield return new ShaderGlobal(
					match.Groups[1].Value,
					type,
					components,
					Initialiser(match.Groups[3].Success ? match.Groups[3].Value.Trim() : null, components));
			};
		}

		static IEnumerable<string> TopLevel(
			string text,
			char separator)
		{
			int depth = 0;
			int start = 0;

			for (int i = 0; i < text.Length; i++)
			{
				if (text[i] is '(' or '{')
					depth++;
				else if (text[i] is ')' or '}')
					depth--;
				else if (text[i] == separator
				         && depth == 0)
				{
					yield return text[start..i];

					start = i + 1;
				};
			};

			yield return text[start..];
		}

		static Vector4 Initialiser(
			string text,
			int components)
		{
			if (string.IsNullOrEmpty(text))
				return Vector4.zero;

			Match constructor = Constructor.Match(text);

			if (constructor.Success)
				text = constructor.Groups[2].Value;
			else if (text.StartsWith('{')
			         && text.EndsWith('}'))
				text = text[1..^1];

			string[] tokens = text.Split(',');
			float[]  values = new float[tokens.Length];

			for (int i = 0; i < tokens.Length; i++)
				if (!TryNumber(tokens[i], out values[i]))
					return Vector4.zero;

			Vector4 result = Vector4.zero;

			if (values.Length == 1)
			{
				for (int i = 0; i < components; i++)
					result[i] = values[0];

				return result;
			};

			for (int i = 0; i < Mathf.Min(values.Length, MaxComponents); i++)
				result[i] = values[i];

			return result;
		}

		static bool TryNumber(
			string token,
			out float value)
		{
			string text = token.Trim().Trim('(', ')').Trim();

			switch (text)
			{
				case "true":
					value = 1f;

					return true;

				case "false":
					value = 0f;

					return true;
			};

			if (text.Length > 1
			    && "fhFH".Contains(text[^1]))
				text = text[..^1];

			return float.TryParse(
				text,
				NumberStyles.Float,
				CultureInfo.InvariantCulture,
				out value);
		}

		#endregion
	};
};
