using System.Collections.Generic;
using System.Linq;


namespace hoZer
{
	/// <summary>Turns leading space indentation into tabs, one tab per detected indent level.</summary>
	public static class Indentation
	{
		const int  DefaultUnit = 4;
		const int  MinimumUnit = 2;
		const char Space       = ' ';
		const char Tab         = '\t';
		const char LineFeed    = '\n';
		const char Return      = '\r';

		public static string Tabify(string content)
		{
			string[] lines = content.Split(LineFeed);
			int      unit  = Unit(lines);

			for (int i = 0; i < lines.Length; i++)
				lines[i] = TabifyLine(lines[i], unit);

			return string.Join(LineFeed, lines);
		}

		// The commonest step up between consecutive indented lines, so one aligned continuation line can't halve it.
		internal static int Unit(IEnumerable<string> lines)
		{
			Dictionary<int, int> steps    = new();
			int                  previous = 0;

			foreach (string line in lines.Where(l => !IsBlank(l)))
			{
				int width = LeadingSpaces(line);

				if (width < 0)
					continue;

				if (width > previous)
					steps[width - previous] = steps.GetValueOrDefault(width - previous) + 1;

				previous = width;
			}

			if (steps.Count == 0)
				return DefaultUnit;

			int unit = steps
				.OrderByDescending(s => s.Value)
				.ThenBy(s => s.Key)
				.First()
				.Key;

			return unit < MinimumUnit ? DefaultUnit : unit;
		}

		static string TabifyLine(
			string line,
			int unit)
		{
			int length = 0;
			int column = 0;

			for (; length < line.Length; length++)
			{
				if (line[length] == Space)
					column++;
				else if (line[length] == Tab)
					column += unit - column % unit;
				else
					break;
			}

			if (line.IndexOf(Space, 0, length) < 0)
				return line;

			return new string(Tab, column / unit) + line.Substring(length);
		}

		// Width of a line's leading spaces, or -1 when its indentation holds a tab and so says nothing about the space unit.
		static int LeadingSpaces(string line)
		{
			int width = 0;

			while (width < line.Length
			       && line[width] == Space)
				width++;

			return width < line.Length && line[width] == Tab ? -1 : width;
		}

		static bool IsBlank(string line)
		{
			return line.All(c => c == Space || c == Tab || c == Return);
		}
	};
};
