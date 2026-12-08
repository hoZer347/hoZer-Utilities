using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static hoZer.Algorithms;


namespace hoZer
{
	sealed public class AlgorithmsSightTests
	{
		const float Tolerance = 0.0001f;

		[Test]
		public void CellSeesItself()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, Vector2Int.zero, grid.CanStep));
		}

		[Test]
		public void AdjacentCellsSeeEachOtherWhenOpen()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, new(1, 0), grid.CanStep));
		}

		[Test]
		public void CardinalLineIsClearWhenOpen()
		{
			const int Columns = 5;
			TestGrid grid = new(Columns, 1);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, new(Columns - 1, 0), grid.CanStep));
		}

		[Test]
		public void CardinalLineIsBlockedByACellBetween()
		{
			const int Columns = 5;
			TestGrid grid = new(Columns, 1);
			grid.Block(new(2, 0));

			Assert.IsFalse(HasLineOfSight(Vector2Int.zero, new(Columns - 1, 0), grid.CanStep));
		}

		[Test]
		public void CardinalLineIsBlockedByAWall()
		{
			const int Columns = 5;
			TestGrid grid = new(Columns, 1);
			grid.Wall(new(1, 0), new(2, 0));

			Assert.IsFalse(HasLineOfSight(Vector2Int.zero, new(Columns - 1, 0), grid.CanStep));
		}

		[Test]
		public void DiagonalLineIsClearWhenOpen()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, new(Size - 1, Size - 1), grid.CanStep));
		}

		[TestCase(1, 0)]
		[TestCase(0, 1)]
		public void DiagonalStepCannotSqueezePastABlockedCorner(
			int x,
			int y)
		{
			const int Size = 2;
			TestGrid grid = new(Size, Size);
			grid.Block(new(x, y));

			Assert.IsFalse(HasLineOfSight(Vector2Int.zero, new(1, 1), grid.CanStep));
		}

		[Test]
		public void DiagonalStepCannotSqueezeThroughAWallBetweenCorners()
		{
			const int Size = 2;
			TestGrid grid = new(Size, Size);
			grid.Wall(new(1, 0), new(1, 1));

			Assert.IsFalse(HasLineOfSight(Vector2Int.zero, new(1, 1), grid.CanStep));
		}

		[Test]
		public void ShallowLineIsClearWhenOpen()
		{
			const int Columns = 3;
			const int Rows = 2;
			TestGrid grid = new(Columns, Rows);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, new(2, 1), grid.CanStep));
		}

		[TestCase(1, 0)]
		[TestCase(1, 1)]
		public void ShallowLineIsBlockedByACellOnIt(
			int x,
			int y)
		{
			const int Columns = 3;
			const int Rows = 2;
			TestGrid grid = new(Columns, Rows);
			grid.Block(new(x, y));

			Assert.IsFalse(HasLineOfSight(Vector2Int.zero, new(2, 1), grid.CanStep));
		}

		[Test]
		public void ShallowLineIgnoresBlockedCellsOffIt()
		{
			const int Columns = 3;
			const int Rows = 2;
			TestGrid grid = new(Columns, Rows);
			grid.Block(new(0, 1));
			grid.Block(new(2, 0));

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, new(2, 1), grid.CanStep));
		}

		[Test]
		public void LineOfSightWorksTowardsLowerCoordinates()
		{
			const int Size = 3;
			Vector2Int from = new(Size - 1, Size - 1);
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(HasLineOfSight(from, Vector2Int.zero, grid.CanStep));

			grid.Block(new(1, 0));

			Assert.IsFalse(HasLineOfSight(from, Vector2Int.zero, grid.CanStep));
		}

		[Test]
		public void StraightLineRejectsAnOffAxisLineThatLineOfSightAccepts()
		{
			const int Columns = 3;
			const int Rows = 2;
			Vector2Int to = new(2, 1);
			TestGrid grid = new(Columns, Rows);

			Assert.IsTrue(HasLineOfSight(Vector2Int.zero, to, grid.CanStep));
			Assert.IsFalse(HasStraightLine(Vector2Int.zero, to, grid.CanStep));
		}

		[TestCase(3, 0)]
		[TestCase(0, 3)]
		[TestCase(3, 3)]
		public void StraightLineIsClearAlongAnAxisOrDiagonal(
			int x,
			int y)
		{
			const int Size = 4;
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(HasStraightLine(Vector2Int.zero, new(x, y), grid.CanStep));
		}

		[Test]
		public void StraightLineIsBlockedByACellOnTheDiagonal()
		{
			const int Size = 4;
			TestGrid grid = new(Size, Size);
			grid.Block(new(1, 1));

			Assert.IsFalse(HasStraightLine(Vector2Int.zero, new(Size - 1, Size - 1), grid.CanStep));
		}

		[Test]
		public void GridNeighboursOfAnInteriorCellAreTheFourCardinals()
		{
			const int Size = 3;
			Vector2Int centre = new(1, 1);
			TestGrid grid = new(Size, Size);

			var neighbours = GridNeighbours(centre, grid.CanStep).ToList();

			CollectionAssert.AreEquivalent(Cardinals.Select(direction => centre + direction), neighbours);
		}

		[Test]
		public void GridNeighboursOfACornerStayInBounds()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			var neighbours = GridNeighbours(Vector2Int.zero, grid.CanStep).ToList();

			CollectionAssert.AreEquivalent(new Vector2Int[] { new(1, 0), new(0, 1) }, neighbours);
		}

		[Test]
		public void GridNeighboursSkipCellsThatCannotBeStepped()
		{
			const int Size = 3;
			Vector2Int centre = new(1, 1);
			Vector2Int blocked = new(1, 2);
			TestGrid grid = new(Size, Size);
			grid.Block(blocked);

			var neighbours = GridNeighbours(centre, grid.CanStep).ToList();

			CollectionAssert.DoesNotContain(neighbours, blocked);
			Assert.AreEqual(Cardinals.Length - 1, neighbours.Count);
		}

		[Test]
		public void DiagonalNeighboursOfAnInteriorCellAreEightInAll()
		{
			const int Size = 3;
			Vector2Int centre = new(1, 1);
			TestGrid grid = new(Size, Size);

			var neighbours = GridNeighboursWithDiagonals(centre, grid.CanStep).ToList();

			CollectionAssert.AreEquivalent(Cardinals.Concat(Diagonals).Select(direction => centre + direction), neighbours);
		}

		[Test]
		public void DiagonalNeighboursOfACornerStayInBounds()
		{
			const int Size = 3;
			TestGrid grid = new(Size, Size);

			var neighbours = GridNeighboursWithDiagonals(Vector2Int.zero, grid.CanStep).ToList();

			CollectionAssert.AreEquivalent(new Vector2Int[] { new(1, 0), new(0, 1), new(1, 1) }, neighbours);
		}

		[TestCase(2, 1)]
		[TestCase(1, 2)]
		public void DiagonalNeighboursSkipACornerCellThatIsBlocked(
			int x,
			int y)
		{
			const int Size = 3;
			Vector2Int centre = new(1, 1);
			Vector2Int diagonal = new(2, 2);
			TestGrid grid = new(Size, Size);
			grid.Block(new(x, y));

			var neighbours = GridNeighboursWithDiagonals(centre, grid.CanStep).ToList();

			CollectionAssert.DoesNotContain(neighbours, diagonal);
		}

		[Test]
		public void CanCutCornerWhenAllFourLegsAreOpen()
		{
			const int Size = 2;
			TestGrid grid = new(Size, Size);

			Assert.IsTrue(CanCutCorner(Vector2Int.zero, new(1, 1), grid.CanStep));
		}

		[Test]
		public void CannotCutACornerWhenTheDiagonalCellIsBlocked()
		{
			const int Size = 2;
			Vector2Int diagonal = new(1, 1);
			TestGrid grid = new(Size, Size);
			grid.Block(diagonal);

			Assert.IsFalse(CanCutCorner(Vector2Int.zero, diagonal, grid.CanStep));
		}

		[TestCase(0, 0, 1, 0)]
		[TestCase(0, 0, 0, 1)]
		[TestCase(1, 0, 1, 1)]
		[TestCase(0, 1, 1, 1)]
		public void CannotCutACornerPastAWallOnAnyLeg(
			int ax,
			int ay,
			int bx,
			int by)
		{
			const int Size = 2;
			TestGrid grid = new(Size, Size);
			grid.Wall(new(ax, ay), new(bx, by));

			Assert.IsFalse(CanCutCorner(Vector2Int.zero, new(1, 1), grid.CanStep));
		}

		[Test]
		public void OctileIsZeroBetweenTheSameCell()
		{
			Assert.AreEqual(0f, Octile(new(2, 3), new(2, 3)));
		}

		[Test]
		public void OctileAlongAnAxisIsTheCellCount()
		{
			const float Expected = 4f;

			Assert.AreEqual(Expected, Octile(Vector2Int.zero, new(0, 4)));
		}

		[Test]
		public void OctileOfAPureDiagonalIsTheCountTimesTheDiagonalLength()
		{
			const int Count = 3;

			Assert.AreEqual(Count * DiagonalLength, Octile(Vector2Int.zero, new(Count, Count)), Tolerance);
		}

		[Test]
		public void OctileMixesDiagonalAndStraightSteps()
		{
			const int Straight = 2;
			const int Across = 3;

			Assert.AreEqual(Straight + Across * DiagonalLength, Octile(Vector2Int.zero, new(Straight + Across, Across)), Tolerance);
		}

		[Test]
		public void OctileIsSymmetric()
		{
			Vector2Int a = new(1, 5);
			Vector2Int b = new(4, 2);

			Assert.AreEqual(Octile(a, b), Octile(b, a), Tolerance);
		}

		[Test]
		public void StepLengthIsOneForACardinalStep()
		{
			Assert.AreEqual(1f, StepLength(Vector2Int.zero, Vector2Int.right));
			Assert.AreEqual(1f, StepLength(Vector2Int.zero, Vector2Int.down));
		}

		[Test]
		public void StepLengthIsRootTwoForADiagonalStep()
		{
			Assert.AreEqual(Mathf.Sqrt(2f), StepLength(Vector2Int.zero, new(1, -1)), Tolerance);
		}

		[Test]
		public void ManhattanIsTheSumOfTheAxisDistances()
		{
			const float Expected = 5f;

			Assert.AreEqual(Expected, Manhattan(new(1, 1), new(3, 4)));
		}

		[Test]
		public void EuclideanIsTheStraightDistance()
		{
			const float Expected = 5f;

			Assert.AreEqual(Expected, Euclidean(Vector2Int.zero, new(3, 4)));
		}
	};
};
