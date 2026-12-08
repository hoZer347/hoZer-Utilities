using System.Collections.Generic;


namespace hoZer
{
	public static partial class Algorithms
	{
		public static Dictionary<_Node, Visit<_Node>> FloodFill<_Node>(
			IEnumerable<Visit<_Node>> seeds,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			float maxCost = float.MaxValue)
		{
			Dictionary<_Node, Visit<_Node>> results = new();
			Dictionary<_Node, float> best = new();
			MinHeap<_Node> heap = new();

			foreach (Visit<_Node> seed in seeds)
			{
				if (!best.TryAdd(seed.Node, seed.Cost))
					continue;

				results[seed.Node] = seed;

				if (seed.Reach != Reach.Blocked)
					heap.Push(seed.Node, seed.Cost);
			};

			Spread(results, best, heap, neighbours, cost, (current, total, passage) =>
			{
				if (total > maxCost)
					return (current < maxCost && passage == Passage.Passable ? Reach.Reached : Reach.Blocked, false);

				return (passage == Passage.Traversable ? Reach.Traversed : Reach.Reached, true);
			});

			return results;
		}

		public static Dictionary<_Node, Visit<_Node>> FloodFill<_Node>(
			_Node start,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			float maxCost = float.MaxValue)
			=> FloodFill(new[] { new Visit<_Node>(0f, Reach.Reached, start) }, neighbours, cost, maxCost);

		public static Dictionary<_Node, Visit<_Node>> RangeFill<_Node>(
			IEnumerable<Visit<_Node>> seeds,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			float minCost,
			float maxCost)
		{
			Dictionary<_Node, Visit<_Node>> results = new();
			Dictionary<_Node, float> best = new();
			MinHeap<_Node> heap = new();

			foreach (Visit<_Node> seed in seeds)
				if (seed.Reach != Reach.Blocked
				    && best.TryAdd(seed.Node, seed.Cost))
					heap.Push(seed.Node, seed.Cost);

			Spread(results, best, heap, neighbours, cost, (current, total, passage) =>
			{
				if (total > maxCost)
					return (Reach.Blocked, false);

				return (total < minCost || passage == Passage.Traversable ? Reach.Traversed : Reach.Reached, true);
			});

			return results;
		}

		public static Dictionary<_Node, Visit<_Node>> RangeFill<_Node>(
			_Node start,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			float minCost,
			float maxCost)
			=> RangeFill(new[] { new Visit<_Node>(0f, Reach.Reached, start) }, neighbours, cost, minCost, maxCost);

		#region Private Functionality

		delegate (Reach reach, bool expand) Judge(
			float current,
			float total,
			Passage passage);

		static void Spread<_Node>(
			Dictionary<_Node, Visit<_Node>> results,
			Dictionary<_Node, float> best,
			MinHeap<_Node> heap,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			Judge judge)
		{
			while (heap.Count > 0)
			{
				(_Node current, float currentCost) = heap.Pop();

				if (currentCost > best[current])
					continue;

				foreach (_Node neighbour in neighbours(current))
				{
					(float stepCost, Passage passage) = cost(current, neighbour);

					if (passage == Passage.Impassable)
					{
						if (best.TryAdd(neighbour, float.MaxValue))
							results[neighbour] = new(float.MaxValue, Reach.Blocked, neighbour);

						continue;
					}

					float total = currentCost + stepCost;

					if (best.TryGetValue(neighbour, out float known)
					    && known <= total)
						continue;

					best[neighbour] = total;
					(Reach reach, bool expand) = judge(currentCost, total, passage);
					results[neighbour] = new(total, reach, neighbour);

					if (expand)
						heap.Push(neighbour, total);
				};
			};
		}

		#endregion
	};
};
