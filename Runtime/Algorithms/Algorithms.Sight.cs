using System;
using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	public static partial class Algorithms
	{
		public static List<_Node> StringPull<_Node>(
			IReadOnlyList<_Node> path,
			Func<_Node, _Node, bool> sight)
		{
			List<_Node> pulled = new();

			if (path.Count == 0)
				return pulled;

			pulled.Add(path[0]);

			for (int i = 0; i < path.Count - 1;)
			{
				int next = i + 1;

				for (int j = path.Count - 1; j > next; j--)
					if (sight(path[i], path[j]))
					{
						next = j;
						break;
					};

				pulled.Add(path[next]);
				i = next;
			};

			return pulled;
		}

		public static bool HasLineOfSight(
			Vector2Int from,
			Vector2Int to,
			CanStep canStep)
		{
			Vector2Int stepX = new(Math.Sign(to.x - from.x), 0);
			Vector2Int stepZ = new(0, Math.Sign(to.y - from.y));
			int dx = Math.Abs(to.x - from.x);
			int dz = Math.Abs(to.y - from.y);
			Vector2Int at = from;

			for (int ix = 0, iz = 0; ix < dx || iz < dz;)
			{
				int order = (1 + 2 * ix) * dz - (1 + 2 * iz) * dx;

				if (order == 0)
				{
					if (!canStep(at, at + stepX)
					    || !canStep(at + stepX, at + stepX + stepZ)
					    || !canStep(at, at + stepZ)
					    || !canStep(at + stepZ, at + stepX + stepZ))
						return false;

					at += stepX + stepZ;
					ix++;
					iz++;
				}
				else if (order < 0)
				{
					if (!canStep(at, at + stepX))
						return false;

					at += stepX;
					ix++;
				}
				else
				{
					if (!canStep(at, at + stepZ))
						return false;

					at += stepZ;
					iz++;
				};
			};

			return true;
		}

		public static bool HasStraightLine(
			Vector2Int from,
			Vector2Int to,
			CanStep canStep)
		{
			Vector2Int delta = to - from;
			bool straight = delta.x == 0 || delta.y == 0 || Math.Abs(delta.x) == Math.Abs(delta.y);

			return straight && HasLineOfSight(from, to, canStep);
		}
	};
};
