using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;


namespace hoZer
{
	/// <summary>The <c>#define</c> macros read from shader source, object-like and function-like, and their expansion.</summary>
	sealed public class ShaderMacros
	{
		const int MaxDepth = 64;

		const string DefinePattern = @"^\s*#\s*define\s+([A-Za-z_]\w*)(?:\(([^)]*)\))?(.*)$";

		static readonly Regex Define = new(DefinePattern, RegexOptions.Compiled | RegexOptions.Singleline);

		readonly Dictionary<string, Macro> m_macros = new();

		sealed class Macro
		{
			public readonly string[] Parameters;
			public readonly string   Body;

			public Macro(
				string[] parameters,
				string body)
			{
				Parameters = parameters;
				Body       = body;
			}
		};

		/// <summary>Reads <paramref name="directive"/>, one whole directive line, and keeps it when it is a <c>#define</c>. A later definition of a name replaces the earlier.</summary>
		public void Add(string directive)
		{
			Match define = Define.Match(directive);

			if (!define.Success)
				return;

			string[] parameters = define.Groups[2].Success ? Parameters(define.Groups[2].Value) : null;

			m_macros[define.Groups[1].Value] = new Macro(parameters, define.Groups[3].Value.Trim());
		}

		/// <summary><paramref name="text"/> with every macro use replaced by its expansion, rescanned as the C preprocessor does.</summary>
		public string Expand(string text)
		{
			return m_macros.Count == 0 ? text : Expand(text, new HashSet<string>(), 0);
		}

		#region Expansion

		string Expand(
			string text,
			HashSet<string> active,
			int depth)
		{
			if (depth > MaxDepth)
				return text;

			StringBuilder result = new(text.Length);
			int           i      = 0;

			while (i < text.Length)
			{
				int end = TokenEnd(text, i);

				if (!IsIdentifierStart(text[i]))
				{
					result.Append(text, i, end - i);

					i = end;

					continue;
				};

				string name = text[i..end];

				i = end;

				if (active.Contains(name)
				    || !m_macros.TryGetValue(name, out Macro macro))
				{
					result.Append(name);

					continue;
				};

				string body = macro.Body;

				if (macro.Parameters != null)
				{
					int open  = SkipWhitespace(text, i);
					int close = open < text.Length && text[open] == '(' ? Closing(text, open) : -1;

					List<string> arguments = close < 0 ? null : Arguments(text[(open + 1)..close]);

					if (arguments == null
					    || arguments.Count != macro.Parameters.Length)
					{
						result.Append(name);

						continue;
					};

					body = Substitute(macro, arguments.ConvertAll(argument => Expand(argument, active, depth + 1)));
					i    = close + 1;
				};

				active.Add(name);
				result.Append(Expand(body, active, depth + 1));
				active.Remove(name);
			};

			return result.ToString();
		}

		static string Substitute(
			Macro macro,
			List<string> arguments)
		{
			StringBuilder result = new(macro.Body.Length);
			int           i      = 0;

			while (i < macro.Body.Length)
			{
				int    end       = TokenEnd(macro.Body, i);
				string token     = macro.Body[i..end];
				int    parameter = IsIdentifierStart(token[0]) ? System.Array.IndexOf(macro.Parameters, token) : -1;

				result.Append(parameter < 0 ? token : arguments[parameter]);

				i = end;
			};

			return result.ToString();
		}

		#endregion

		#region Tokens

		static string[] Parameters(string list)
		{
			if (string.IsNullOrWhiteSpace(list))
				return System.Array.Empty<string>();

			string[] parameters = list.Split(',');

			for (int i = 0; i < parameters.Length; i++)
				parameters[i] = parameters[i].Trim();

			return parameters;
		}

		static List<string> Arguments(string text)
		{
			List<string> arguments = new();

			if (string.IsNullOrWhiteSpace(text))
				return arguments;

			int depth = 0;
			int start = 0;

			for (int i = 0; i < text.Length; i++)
			{
				if (text[i] == '(')
					depth++;
				else if (text[i] == ')')
					depth--;
				else if (text[i] == ','
				         && depth == 0)
				{
					arguments.Add(text[start..i].Trim());

					start = i + 1;
				};
			};

			arguments.Add(text[start..].Trim());

			return arguments;
		}

		static int TokenEnd(
			string text,
			int start)
		{
			char first = text[start];

			if (!IsIdentifierStart(first)
			    && !StartsNumber(text, start))
				return start + 1;

			int end = start + 1;

			while (end < text.Length
			       && (IsIdentifierPart(text[end])
			           || !IsIdentifierStart(first)
			           && text[end] == '.'))
				end++;

			return end;
		}

		static bool StartsNumber(
			string text,
			int start)
		{
			return char.IsDigit(text[start])
			       || text[start] == '.'
			       && start + 1 < text.Length
			       && char.IsDigit(text[start + 1]);
		}

		static int SkipWhitespace(
			string text,
			int start)
		{
			while (start < text.Length
			       && char.IsWhiteSpace(text[start]))
				start++;

			return start;
		}

		static int Closing(
			string text,
			int open)
		{
			int depth = 0;

			for (int i = open; i < text.Length; i++)
			{
				if (text[i] == '(')
					depth++;
				else if (text[i] == ')'
				         && --depth == 0)
					return i;
			};

			return -1;
		}

		static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';

		static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';

		#endregion
	};
};
