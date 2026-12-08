using System.Collections.Generic;


namespace hoZer
{
	sealed public class MinHeap<_Element>
	{
		public int Count => items.Count;

		public void Clear() => items.Clear();

		public void Push(
			_Element element,
			float priority)
		{
			items.Add((element, priority));

			for (int child = items.Count - 1; child > 0;)
			{
				int parent = (child - 1) / Arity;

				if (items[parent].priority <= items[child].priority)
					return;

				Swap(parent, child);
				child = parent;
			};
		}

		public (_Element element, float priority) Pop()
		{
			(_Element element, float priority) top = items[0];
			int last = items.Count - 1;

			items[0] = items[last];
			items.RemoveAt(last);

			for (int parent = 0; parent * Arity + 1 < items.Count;)
			{
				int left = parent * Arity + 1;
				int right = left + 1;
				int smallest = right < items.Count && items[right].priority < items[left].priority ? right : left;

				if (items[parent].priority <= items[smallest].priority)
					break;

				Swap(parent, smallest);
				parent = smallest;
			};

			return top;
		}

		#region Private Functionality

		const int Arity = 2;

		readonly List<(_Element element, float priority)> items = new();

		void Swap(
			int a,
			int b) => (items[a], items[b]) = (items[b], items[a]);

		#endregion
	};
};
