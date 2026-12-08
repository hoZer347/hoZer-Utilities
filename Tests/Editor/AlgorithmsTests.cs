using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static hoZer.Algorithms;


namespace hoZer
{
	sealed public class AlgorithmsTests
	{
		[Test]
		public void AStarSameStartAndGoalReturnsTheSingleNode()
		{
			const int Size = 3;
			const float StartCost = 0f;
			TestGrid grid = new(Size, Size);

			var path = Route(grid, Vector2Int.zero, Vector2Int.zero);

			Assert.AreEqual(1, path.Count);
			Assert.AreEqual(Vector2Int.zero, path[0].Node);
			Assert.AreEqual(StartCost, path[0].Cost);
		}

		[Test]
		public void AStarStraightLineIsOptimalAndRunsStartToGoal()
		{
			const int Columns = 5;
			Vector2Int goal = new(Columns - 1, 0);
			TestGrid grid = new(Columns, 1);

			var path = Route(grid, Vector2Int.zero, goal);

			Assert.AreEqual(Columns, path.Count);
			Assert.AreEqual(Vector2Int.zero, path[0].Node);
			Assert.AreEqual(goal, path[path.Count - 1].Node);
		}

		[Test]
		public void AStarCostsAscendAlongThePath()
		{
			const int Size = 5;
			TestGrid grid = new(Size, Size);

			var path = Route(grid, Vector2Int.zero, new(Size - 1, Size - 1));

			for (int i = 1; i < path.Count; i++)
				Assert.Greater(path[i].Cost, path[i - 1].Cost);
		}

		[Test]
		public void AStarOpenGridPathIsAsShortAsTheManhattanDistance()
		{
			const int Size = 5;
			Vector2Int goal = new(Size - 1, Size - 1);
			TestGrid grid = new(Size, Size);

			var path = Route(grid, Vector2Int.zero, goal);

			Assert.AreEqual(Manhattan(Vector2Int.zero, goal) + 1, path.Count);
		}

		[Test]
		public void AStarConsecutiveNodesAreAdjacent()
		{
			const int Size = 5;
			TestGrid grid = new(Size, Size);
			grid.Block(new(2, 1));
			grid.Block(new(2, 2));

			var path = Route(grid, Vector2Int.zero, new(Size - 1, Size - 1));

			for (int i = 1; i < path.Count; i++)
				Assert.AreEqual(TestGrid.DefaultCost, Manhattan(path[i - 1].Node, path[i].Node));
		}

		[Test]
		public void AStarReturnsNullWhenTheGoalIsWalledOff()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			for (int y = 0; y < Size; y++)
				grid.Block(new(1, y));

			Assert.IsNull(Route(grid, Vector2Int.zero, new(Size - 1, 0)));
		}

		[Test]
		public void AStarNavigatesAroundAnObstacle()
		{
			const int Size = 3;
			const int Steps = 4;
			Vector2Int obstacle = new(1, 1);
			TestGrid grid = new(Size, Size);
			grid.Block(obstacle);

			var path = Route(grid, new(0, 1), new(2, 1));

			Assert.AreEqual(Steps + 1, path.Count);
			Assert.IsFalse(path.Any(visit => visit.Node == obstacle));
		}

		[Test]
		public void AStarWallForcesTheDetour()
		{
			const int Size = 2;
			const int Steps = 3;
			TestGrid grid = new(Size, Size);
			grid.Wall(Vector2Int.zero, new(1, 0));

			var path = Route(grid, Vector2Int.zero, new(1, 0));

			Assert.AreEqual(Steps + 1, path.Count);
			Assert.AreEqual(Steps * TestGrid.DefaultCost, path[path.Count - 1].Cost);
		}

		[Test]
		public void AStarPrefersTheCheaperRoute()
		{
			const int Columns = 3;
			const int Rows = 2;
			const float Price = 10f;
			const float Cheapest = 4f;
			Vector2Int detour = new(1, 1);
			TestGrid grid = new(Columns, Rows);
			grid.SetCost(new(1, 0), Price);

			var path = Route(grid, Vector2Int.zero, new(2, 0));

			Assert.AreEqual(Cheapest, path[path.Count - 1].Cost);
			Assert.IsTrue(path.Any(visit => visit.Node == detour));
		}

		[Test]
		public void AStarMarksTraversableCellsTraversedAndTheRestReached()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			grid.MakeTraversable(new(1, 0));

			var path = Route(grid, Vector2Int.zero, new(2, 0));

			Assert.AreEqual(Reach.Reached, path[0].Reach);
			Assert.AreEqual(Reach.Traversed, path[1].Reach);
			Assert.AreEqual(Reach.Reached, path[2].Reach);
		}

		[Test]
		public void AStarEuclideanHeuristicFindsTheOptimalCost()
		{
			const int Size = 5;
			Vector2Int goal = new(Size - 1, Size - 1);
			TestGrid grid = new(Size, Size);

			var path = AStar<Vector2Int>(Vector2Int.zero, goal, grid.Neighbours, grid.Cost, Euclidean);

			Assert.AreEqual(Manhattan(Vector2Int.zero, goal), path[path.Count - 1].Cost);
		}

		[Test]
		public void AStarWithNoEstimateFindsTheSameCostAsManhattan()
		{
			const int Size = 5;
			Vector2Int goal = new(Size - 1, Size - 1);
			TestGrid grid = new(Size, Size);

			for (int y = 0; y < Size - 1; y++)
				grid.Block(new(1, y));

			for (int y = 1; y < Size; y++)
				grid.Block(new(3, y));

			var guided = Route(grid, Vector2Int.zero, goal);
			var blind = AStar<Vector2Int>(Vector2Int.zero, goal, grid.Neighbours, grid.Cost, NoEstimate);

			Assert.AreEqual(guided[guided.Count - 1].Cost, blind[blind.Count - 1].Cost);
		}

		[Test]
		public void StringPullOfAnEmptyPathIsEmpty()
		{
			var pulled = StringPull<Vector2Int>(new List<Vector2Int>(), Always);

			Assert.IsEmpty(pulled);
		}

		[Test]
		public void StringPullKeepsASingleNode()
		{
			List<Vector2Int> path = new() { Vector2Int.zero };

			CollectionAssert.AreEqual(path, StringPull<Vector2Int>(path, Always));
		}

		[Test]
		public void StringPullKeepsTwoNodes()
		{
			List<Vector2Int> path = new() { Vector2Int.zero, new(3, 0) };

			CollectionAssert.AreEqual(path, StringPull<Vector2Int>(path, Always));
		}

		[Test]
		public void StringPullWithSightEverywhereKeepsOnlyTheEnds()
		{
			const int Columns = 5;
			List<Vector2Int> path = Enumerable.Range(0, Columns).Select(x => new Vector2Int(x, 0)).ToList();

			var pulled = StringPull<Vector2Int>(path, Always);

			CollectionAssert.AreEqual(new[] { path[0], path[path.Count - 1] }, pulled);
		}

		[Test]
		public void StringPullWithNoSightKeepsEveryNode()
		{
			const int Columns = 5;
			List<Vector2Int> path = Enumerable.Range(0, Columns).Select(x => new Vector2Int(x, 0)).ToList();

			var pulled = StringPull<Vector2Int>(path, Never);

			CollectionAssert.AreEqual(path, pulled);
		}

		[Test]
		public void StringPullTurnsAnLShapeIntoOneDiagonal()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);
			List<Vector2Int> path = new() { Vector2Int.zero, new(1, 0), new(1, 1) };

			var pulled = StringPull<Vector2Int>(path, (a, b) => HasStraightLine(a, b, grid.CanStep));

			CollectionAssert.AreEqual(new Vector2Int[] { Vector2Int.zero, new(1, 1) }, pulled);
		}

		[Test]
		public void StringPullKeepsTheCornerWhenAnObstacleBlocksTheDiagonal()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);
			grid.Block(new(0, 1));
			List<Vector2Int> path = new() { Vector2Int.zero, new(1, 0), new(1, 1) };

			var pulled = StringPull<Vector2Int>(path, (a, b) => HasStraightLine(a, b, grid.CanStep));

			CollectionAssert.AreEqual(path, pulled);
		}

		[Test]
		public void StringPullTakesTheFurthestVisibleNodeFirst()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);
			grid.Block(new(1, 1));
			List<Vector2Int> path = new() { Vector2Int.zero, new(0, 1), new(0, 2), new(1, 2), new(2, 2) };

			var pulled = StringPull<Vector2Int>(path, (a, b) => HasStraightLine(a, b, grid.CanStep));

			CollectionAssert.AreEqual(new Vector2Int[] { Vector2Int.zero, new(0, 2), new(2, 2) }, pulled);
		}

		[Test]
		public void StringPullCollapsesAnOpenGridRouteWithFullLineOfSight()
		{
			const int Columns = 4;
			const int Rows = 2;
			Vector2Int goal = new(Columns - 1, 1);
			TestGrid grid = new(Columns, Rows);
			List<Vector2Int> path = Route(grid, Vector2Int.zero, goal).Select(visit => visit.Node).ToList();

			var pulled = StringPull<Vector2Int>(path, (a, b) => HasLineOfSight(a, b, grid.CanStep));

			CollectionAssert.AreEqual(new[] { Vector2Int.zero, goal }, pulled);
		}

		#region Private Functionality

		const float Estimate = 0f;

		static List<Visit<Vector2Int>> Route(
			TestGrid grid,
			Vector2Int start,
			Vector2Int goal) => AStar<Vector2Int>(start, goal, grid.Neighbours, grid.Cost, Manhattan);

		static float NoEstimate(
			Vector2Int from,
			Vector2Int to) => Estimate;

		static bool Always(
			Vector2Int from,
			Vector2Int to) => true;

		static bool Never(
			Vector2Int from,
			Vector2Int to) => false;

		#endregion
	};
};
