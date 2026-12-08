using System;
using UnityEngine;


namespace hoZer
{
	/// <summary>Clip lengths measured off the sheet itself, from the last non-empty cell rather than the first gap.</summary>
	public static class SpriteSheetScanner
	{
		/// <summary>Frames per clip, top row first. Null when the sheet is not readable, so the caller can decode the source file instead.</summary>
		public static int[] Measure(
			Texture2D sheet,
			Vector2Int cell,
			byte alphaThreshold = 1)
		{
			if (sheet == null
			    || cell.x <= 0
			    || cell.y <= 0)
				return Array.Empty<int>();

			if (!sheet.isReadable)
				return null;

			int columns = sheet.width / cell.x;
			int rows = sheet.height / cell.y;

			if (columns <= 0
			    || rows <= 0)
				return Array.Empty<int>();

			Color32[] pixels = sheet.GetPixels32();
			int[] lengths = new int[rows];

			for (int row = 0; row < rows; row++)
			{
				// Clip 0 is the top of the sheet, but pixel row 0 is the bottom of it.
				int bottom = sheet.height - (row + 1) * cell.y;
				int last = -1;

				for (int column = 0; column < columns; column++)
					if (!IsEmpty(pixels, sheet.width, column * cell.x, bottom, cell, alphaThreshold))
						last = column;

				lengths[row] = last + 1;
			};

			return lengths;
		}

		static bool IsEmpty(
			Color32[] pixels,
			int stride,
			int x,
			int y,
			Vector2Int cell,
			byte alphaThreshold)
		{
			for (int row = y; row < y + cell.y; row++)
			{
				int start = row * stride;

				for (int column = x; column < x + cell.x; column++)
					if (pixels[start + column].a >= alphaThreshold)
						return false;
			};

			return true;
		}
	};
};
