using System;
using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	public static partial class Algorithms
	{
		public enum Passage
		{
			Passable,
			Impassable,
			Traversable,
		};

		public enum Reach
		{
			Reached,
			Blocked,
			Traversed,
		};

		public delegate IEnumerable<_Node> Neighbours<_Node>(_Node node);
		public delegate (float cost, Passage passage) StepCost<_Node>(
			_Node from,
			_Node to);
		public delegate float Heuristic<_Node>(
			_Node from,
			_Node to);
		public delegate bool CanStep(
			Vector2Int from,
			Vector2Int to);

		public readonly struct Visit<_Node>
		{
			public readonly float Cost;
			public readonly Reach Reach;
			public readonly _Node Node;

			public Visit(
				float cost,
				Reach reach,
				_Node node)
			{
				Cost = cost;
				Reach = reach;
				Node = node;
			}
		};

		public static readonly Vector2Int[] Cardinals = { Vector2Int.up, Vector2Int.down, Vector2Int.right, Vector2Int.left };
		public static readonly Vector2Int[] Diagonals = { new(1, 1), new(1, -1), new(-1, 1), new(-1, -1) };
		public static readonly float DiagonalLength = Mathf.Sqrt(2f);

		public static float Manhattan(
			Vector2Int a,
			Vector2Int b) => Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);

		public static float Euclidean(
			Vector2Int a,
			Vector2Int b) => Vector2Int.Distance(a, b);

		public static float Octile(
			Vector2Int a,
			Vector2Int b)
		{
			int dx = Math.Abs(a.x - b.x);
			int dz = Math.Abs(a.y - b.y);

			return Math.Max(dx, dz) + (DiagonalLength - 1f) * Math.Min(dx, dz);
		}

		public static float StepLength(
			Vector2Int from,
			Vector2Int to) => from.x != to.x && from.y != to.y ? DiagonalLength : 1f;

		public static IEnumerable<Vector2Int> GridNeighbours(
			Vector2Int node,
			CanStep canStep)
		{
			foreach (Vector2Int direction in Cardinals)
				if (canStep(node, node + direction))
					yield return node + direction;
		}

		public static IEnumerable<Vector2Int> GridNeighboursWithDiagonals(
			Vector2Int node,
			CanStep canStep)
		{
			foreach (Vector2Int neighbour in GridNeighbours(node, canStep))
				yield return neighbour;

			foreach (Vector2Int direction in Diagonals)
				if (CanCutCorner(node, direction, canStep))
					yield return node + direction;
		}

		public static bool CanCutCorner(
			Vector2Int node,
			Vector2Int diagonal,
			CanStep canStep)
		{
			Vector2Int stepX = new(diagonal.x, 0);
			Vector2Int stepZ = new(0, diagonal.y);

			return canStep(node, node + stepX)
			       && canStep(node + stepX, node + diagonal)
			       && canStep(node, node + stepZ)
			       && canStep(node + stepZ, node + diagonal);
		}
	};
};
