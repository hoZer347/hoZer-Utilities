using System.Collections.Generic;


namespace hoZer
{
	public static partial class Algorithms
	{
		public static List<Visit<_Node>> AStar<_Node>(
			_Node start,
			_Node goal,
			Neighbours<_Node> neighbours,
			StepCost<_Node> cost,
			Heuristic<_Node> heuristic)
		{
			EqualityComparer<_Node> same = EqualityComparer<_Node>.Default;
			Dictionary<_Node, float> known = new() { [start] = 0f };
			Dictionary<_Node, _Node> cameFrom = new();
			Dictionary<_Node, Passage> passages = new() { [start] = Passage.Passable };
			HashSet<_Node> closed = new();
			MinHeap<_Node> open = new();

			open.Push(start, heuristic(start, goal));

			while (open.Count > 0)
			{
				_Node current = open.Pop().element;

				if (!closed.Add(current))
					continue;

				if (same.Equals(current, goal))
					return Trace(cameFrom, known, passages, current);

				foreach (_Node neighbour in neighbours(current))
				{
					if (closed.Contains(neighbour))
						continue;

					(float stepCost, Passage passage) = cost(current, neighbour);

					if (passage == Passage.Impassable)
						continue;

					float tentative = known[current] + stepCost;

					if (known.TryGetValue(neighbour, out float previous)
					    && tentative >= previous)
						continue;

					known[neighbour] = tentative;
					cameFrom[neighbour] = current;
					passages[neighbour] = passage;
					open.Push(neighbour, tentative + heuristic(neighbour, goal));
				};
			};

			return null;
		}

		#region Private Functionality

		static List<Visit<_Node>> Trace<_Node>(
			Dictionary<_Node, _Node> cameFrom,
			Dictionary<_Node, float> known,
			Dictionary<_Node, Passage> passages,
			_Node end)
		{
			List<Visit<_Node>> path = new();

			for (_Node node = end; ; node = cameFrom[node])
			{
				path.Add(new(known[node], passages[node] == Passage.Traversable ? Reach.Traversed : Reach.Reached, node));

				if (!cameFrom.ContainsKey(node))
					break;
			};

			path.Reverse();

			return path;
		}

		#endregion
	};
};
