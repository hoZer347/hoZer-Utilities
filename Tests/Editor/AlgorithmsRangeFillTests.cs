using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static hoZer.Algorithms;


namespace hoZer
{
	sealed public class AlgorithmsRangeFillTests
	{
		[Test]
		public void StartIsNotInTheResults()
		{
			const int Columns = 5;
			TestGrid grid = new(Columns, 1);

			var fill = Range(grid, 1f, 2f);

			Assert.IsFalse(fill.ContainsKey(Vector2Int.zero));
		}

		[Test]
		public void CellsBelowMinCostAreTraversed()
		{
			const int Columns = 5;
			const float Min = 2f;
			const float Max = 3f;
			TestGrid grid = new(Columns, 1);

			var fill = Range(grid, Min, Max);

			Assert.AreEqual(Reach.Traversed, fill[new(1, 0)].Reach);
		}

		[Test]
		public void CellsAtMinAndMaxCostAreReached()
		{
			const int Columns = 5;
			const int Min = 2;
			const int Max = 3;
			TestGrid grid = new(Columns, 1);

			var fill = Range(grid, Min, Max);

			Assert.AreEqual(Reach.Reached, fill[new(Min, 0)].Reach);
			Assert.AreEqual(Reach.Reached, fill[new(Max, 0)].Reach);
		}

		[Test]
		public void CellsBeyondMaxCostAreBlocked()
		{
			const int Columns = 5;
			const int Max = 3;
			TestGrid grid = new(Columns, 1);

			var fill = Range(grid, 2f, Max);

			Assert.AreEqual(Reach.Blocked, fill[new(Max + 1, 0)].Reach);
		}

		[Test]
		public void TraversableCellInRangeIsTraversed()
		{
			const int Columns = 5;
			const float Min = 0f;
			const float Max = 3f;
			TestGrid grid = new(Columns, 1);
			grid.MakeTraversable(new(2, 0));

			var fill = Range(grid, Min, Max);

			Assert.AreEqual(Reach.Traversed, fill[new(2, 0)].Reach);
		}

		[Test]
		public void ImpassableCellIsMarkedBlocked()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			grid.Block(new(1, 0));

			var fill = RangeFill<Vector2Int>(Vector2Int.zero, grid.BoundedNeighbours, grid.Cost, 0f, float.MaxValue);

			Assert.AreEqual(Reach.Blocked, fill[new(1, 0)].Reach);
			Assert.IsFalse(fill.ContainsKey(new(2, 0)));
		}

		[Test]
		public void MinCostZeroMatchesFloodFillApartFromTheStart()
		{
			const int Size = 5;
			const float Max = 3f;
			Vector2Int centre = new(2, 2);
			TestGrid grid = new(Size, Size);

			var range = RangeFill<Vector2Int>(centre, grid.Neighbours, grid.Cost, 0f, Max);
			var flood = FloodFill<Vector2Int>(centre, grid.Neighbours, grid.Cost, Max);

			Assert.AreEqual(flood.Count - 1, range.Count);

			foreach (KeyValuePair<Vector2Int, Visit<Vector2Int>> entry in range)
			{
				Assert.AreEqual(flood[entry.Key].Cost, entry.Value.Cost);
				Assert.AreEqual(flood[entry.Key].Reach, entry.Value.Reach);
			};
		}

		[Test]
		public void MinAboveMaxYieldsNoReachedCells()
		{
			const int Columns = 5;
			const float Min = 4f;
			const float Max = 2f;
			TestGrid grid = new(Columns, 1);

			var fill = Range(grid, Min, Max);

			Assert.IsEmpty(fill.Values.Where(visit => visit.Reach == Reach.Reached));
		}

		[Test]
		public void SeedsAreNotInTheResults()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(0f, Reach.Reached, Vector2Int.zero) };

			var fill = RangeFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, 0f, float.MaxValue);

			Assert.IsFalse(fill.ContainsKey(Vector2Int.zero));
		}

		[Test]
		public void TwoSeedsCoverMoreThanOne()
		{
			const int Columns = 7;
			const float Max = 2f;
			const int PerSeed = 2;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds =
			{
				new(0f, Reach.Reached, Vector2Int.zero),
				new(0f, Reach.Reached, new(Columns - 1, 0)),
			};

			var one = RangeFill<Vector2Int>(Vector2Int.zero, grid.Neighbours, grid.Cost, 0f, Max);
			var two = RangeFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, 0f, Max);

			Assert.AreEqual(PerSeed, TestGrid.CountReached(one.Values));
			Assert.AreEqual(PerSeed * seeds.Length, TestGrid.CountReached(two.Values));
		}

		[Test]
		public void BlockedSeedIsNotExpanded()
		{
			const int Columns = 3;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(0f, Reach.Blocked, Vector2Int.zero) };

			var fill = RangeFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, 0f, float.MaxValue);

			Assert.IsEmpty(fill);
		}

		[Test]
		public void SeedCostShiftsTheEffectiveRange()
		{
			const int Columns = 5;
			const float SeedCost = 1f;
			const float Min = 2f;
			const float Max = 3f;
			TestGrid grid = new(Columns, 1);
			Visit<Vector2Int>[] seeds = { new(SeedCost, Reach.Reached, Vector2Int.zero) };

			var fill = RangeFill<Vector2Int>(seeds, grid.Neighbours, grid.Cost, Min, Max);

			Assert.AreEqual(Reach.Reached, fill[new(1, 0)].Reach);
			Assert.AreEqual(Reach.Reached, fill[new(2, 0)].Reach);
			Assert.AreEqual(Reach.Blocked, fill[new(3, 0)].Reach);
		}

		#region Private Functionality

		static Dictionary<Vector2Int, Visit<Vector2Int>> Range(
			TestGrid grid,
			float min,
			float max) => RangeFill<Vector2Int>(Vector2Int.zero, grid.Neighbours, grid.Cost, min, max);

		#endregion
	};
};
