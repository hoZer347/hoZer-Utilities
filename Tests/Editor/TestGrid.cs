using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace hoZer
{
	sealed public class TestGrid
	{
		public const float DefaultCost = 1f;

		public TestGrid(
			int columns,
			int rows)
		{
			this.columns = columns;
			this.rows = rows;
		}

		public static int CountReached(IEnumerable<Algorithms.Visit<Vector2Int>> visits) => visits.Count(visit => visit.Reach == Algorithms.Reach.Reached);

		public void Block(Vector2Int cell) => blocked.Add(cell);

		public void SetCost(
			Vector2Int cell,
			float cost) => costs[cell] = cost;

		public void MakeTraversable(Vector2Int cell) => traversable.Add(cell);

		public void Wall(
			Vector2Int a,
			Vector2Int b)
		{
			walls.Add((a, b));
			walls.Add((b, a));
		}

		public bool Contains(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < columns && cell.y < rows;

		public bool CanStep(
			Vector2Int from,
			Vector2Int to) => Contains(from) && Contains(to) && !blocked.Contains(to) && !walls.Contains((from, to));

		public IEnumerable<Vector2Int> Neighbours(Vector2Int node) => Algorithms.GridNeighbours(node, CanStep);

		public IEnumerable<Vector2Int> BoundedNeighbours(Vector2Int node) => Algorithms.GridNeighbours(node, StepWithin);

		public (float cost, Algorithms.Passage passage) Cost(
			Vector2Int from,
			Vector2Int to)
		{
			if (!CanStep(from, to))
				return (NoCost, Algorithms.Passage.Impassable);

			float cost = costs.TryGetValue(to, out float set) ? set : DefaultCost;

			return (cost, traversable.Contains(to) ? Algorithms.Passage.Traversable : Algorithms.Passage.Passable);
		}

		#region Private Functionality

		const float NoCost = 0f;

		readonly int columns;
		readonly int rows;
		readonly HashSet<Vector2Int> blocked = new();
		readonly HashSet<Vector2Int> traversable = new();
		readonly Dictionary<Vector2Int, float> costs = new();
		readonly HashSet<(Vector2Int, Vector2Int)> walls = new();

		bool StepWithin(
			Vector2Int from,
			Vector2Int to) => Contains(to);

		#endregion
	};
};
