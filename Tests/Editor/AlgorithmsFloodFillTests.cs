using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static hoZer.Algorithms;


namespace hoZer
{
	sealed public class AlgorithmsFloodFillTests
	{
		[Test]
		public void SingleCellGridReturnsOnlyTheStart()
		{
			const int Size = 1;
			TestGrid grid = new(Size, Size);

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(Size * Size, fill.Count);
		}

		[Test]
		public void StartIsReachedAtZeroCost()
		{
			const int Size = 3;
			const float StartCost = 0f;
			TestGrid grid = new(Size, Size);

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(StartCost, fill[Vector2Int.zero].Cost);
			Assert.AreEqual(Reach.Reached, fill[Vector2Int.zero].Reach);
		}

		[Test]
		public void OpenGridReachesEveryCell()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(Size * Size, fill.Count);
		}

		[Test]
		public void CostIsTheSumOfTheCellsEntered()
		{
			const int Size = 5;
			Vector2Int target = new(2, 3);
			TestGrid grid = new(Size, Size);

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual((target.x + target.y) * TestGrid.DefaultCost, fill[target].Cost);
		}

		[Test]
		public void StepCostIsTheCostOfTheCellEntered()
		{
			const int Columns = 3;
			const float Price = 3f;
			TestGrid grid = new(Columns, 1);
			grid.SetCost(new(1, 0), Price);

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(Price, fill[new(1, 0)].Cost);
			Assert.AreEqual(Price + TestGrid.DefaultCost, fill[new(2, 0)].Cost);
		}

		[Test]
		public void WallForcesTheCostOfTheDetour()
		{
			const int Size = 2;
			const float Detour = 3f;
			TestGrid grid = new(Size, Size);
			grid.Wall(Vector2Int.zero, new(1, 0));

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(Detour, fill[new(1, 0)].Cost);
		}

		[Test]
		public void MaxCostLimitsTheReach()
		{
			const int Columns = 5;
			const int Budget = 2;
			TestGrid grid = new(Columns, 1);

			var fill = Flood(grid, Vector2Int.zero, Budget);

			Assert.AreEqual(Reach.Reached, fill[new(Budget, 0)].Reach);
			Assert.AreEqual(Reach.Blocked, fill[new(Budget + 1, 0)].Reach);
			Assert.IsFalse(fill.ContainsKey(new(Budget + 2, 0)));
		}

		[Test]
		public void ExpensiveCellIsEnteredWithMovementLeftButNotExpanded()
		{
			const int Columns = 3;
			const float Price = 5f;
			const float Budget = 3f;
			TestGrid grid = new(Columns, 1);
			grid.SetCost(new(1, 0), Price);

			var fill = Flood(grid, Vector2Int.zero, Budget);

			Assert.AreEqual(Reach.Reached, fill[new(1, 0)].Reach);
			Assert.AreEqual(Price, fill[new(1, 0)].Cost);
			Assert.IsFalse(fill.ContainsKey(new(2, 0)));
		}

		[Test]
		public void TraversableCellStaysBlockedWhenItOverrunsTheBudget()
		{
			const int Columns = 3;
			const float Price = 5f;
			const float Budget = 3f;
			TestGrid grid = new(Columns, 1);
			grid.SetCost(new(1, 0), Price);
			grid.MakeTraversable(new(1, 0));

			var fill = Flood(grid, Vector2Int.zero, Budget);

			Assert.AreEqual(Reach.Blocked, fill[new(1, 0)].Reach);
		}

		[Test]
		public void ExpensiveCellIsBlockedWithNoMovementLeft()
		{
			const int Columns = 3;
			const float Price = 5f;
			const float Budget = 1f;
			TestGrid grid = new(Columns, 1);
			grid.SetCost(new(2, 0), Price);

			var fill = Flood(grid, Vector2Int.zero, Budget);

			Assert.AreEqual(Reach.Reached, fill[new(1, 0)].Reach);
			Assert.AreEqual(Reach.Blocked, fill[new(2, 0)].Reach);
		}

		[Test]
		public void ImpassableCellIsMarkedBlockedAndNotCrossed()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			grid.Block(new(1, 0));

			var fill = FloodFill<Vector2Int>(Vector2Int.zero, grid.BoundedNeighbours, grid.Cost);

			Assert.AreEqual(Reach.Blocked, fill[new(1, 0)].Reach);
			Assert.IsFalse(fill.ContainsKey(new(2, 0)));
		}

		[Test]
		public void BlockedCellIsAbsentWhenNeighboursSkipIt()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			grid.Block(new(1, 0));

			var fill = Flood(grid, Vector2Int.zero);

			Assert.IsFalse(fill.ContainsKey(new(1, 0)));
		}

		[Test]
		public void TraversableCellIsMarkedTraversedAndExpanded()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			grid.MakeTraversable(new(1, 0));

			var fill = Flood(grid, Vector2Int.zero);

			Assert.AreEqual(Reach.Traversed, fill[new(1, 0)].Reach);
			Assert.AreEqual(Reach.Reached, fill[new(2, 0)].Reach);
		}

		[Test]
		public void TwoSeedsCoverMoreThanOne()
		{
			const int Columns = 7;
			const int Budget = 2;
			TestGrid grid = new(Columns, 1);
			Vector2Int far = new(Columns - 1, 0);
			Visit<Vector2Int>[] seeds =
			{
				new(0f, Reach.Reached, Vector2Int.zero),
				new(0f, Reach.Reached, far),
			};

			var one = Flood(grid, Vector2Int.zero, Budget);
			var two = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, Budget);

			Assert.AreEqual(Budget + 1, TestGrid.CountReached(one.Values));
			Assert.AreEqual((Budget + 1) * seeds.Length, TestGrid.CountReached(two.Values));
		}

		[Test]
		public void BlockedSeedIsKeptButNotExpanded()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(0f, Reach.Blocked, new(1, 0)) };

			var fill = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost);

			Assert.AreEqual(seeds.Length, fill.Count);
			Assert.AreEqual(Reach.Blocked, fill[new(1, 0)].Reach);
		}

		[Test]
		public void FirstSeedWinsOnADuplicateNode()
		{
			const int Columns = 2;
			const float FirstCost = 2f;
			const float SecondCost = 0f;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds =
			{
				new(FirstCost, Reach.Reached, Vector2Int.zero),
				new(SecondCost, Reach.Reached, Vector2Int.zero),
			};

			var fill = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost);

			Assert.AreEqual(FirstCost, fill[Vector2Int.zero].Cost);
		}

		[Test]
		public void SeedCostOffsetsTheFill()
		{
			const int Columns = 3;
			const float SeedCost = 3f;
			const float Budget = 4f;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(SeedCost, Reach.Reached, Vector2Int.zero) };

			var fill = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, Budget);

			Assert.AreEqual(Reach.Reached, fill[new(1, 0)].Reach);
			Assert.AreEqual(SeedCost + TestGrid.DefaultCost, fill[new(1, 0)].Cost);
			Assert.AreEqual(Reach.Blocked, fill[new(2, 0)].Reach);
		}

		[Test]
		public void TraversedSeedIsExpanded()
		{
			const int Columns = 2;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(0f, Reach.Traversed, Vector2Int.zero) };

			var fill = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost);

			Assert.IsTrue(fill.ContainsKey(new(1, 0)));
		}

		[Test]
		public void SingleSeedAtZeroMatchesTheStartOverload()
		{
			const int Size = 4;
			TestGrid grid = new(Size, Size);
			grid.SetCost(new(1, 1), 3f);
			grid.Block(new(2, 2));
			Visit<Vector2Int>[] seeds = { new(0f, Reach.Reached, Vector2Int.zero) };

			var fromStart = Flood(grid, Vector2Int.zero);
			var fromSeed = FloodFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost);

			Assert.AreEqual(fromStart.Count, fromSeed.Count);

			foreach (KeyValuePair<Vector2Int, Visit<Vector2Int>> entry in fromStart)
			{
				Assert.AreEqual(entry.Value.Cost, fromSeed[entry.Key].Cost);
				Assert.AreEqual(entry.Value.Reach, fromSeed[entry.Key].Reach);
			};
		}

		#region Private Functionality

		static Dictionary<Vector2Int, Visit<Vector2Int>> Flood(
			TestGrid grid,
			Vector2Int start,
			float maxCost = float.MaxValue) => FloodFill<Vector2Int>(start, grid.Neighbours, grid.Cost, maxCost);

		#endregion
	};
};
