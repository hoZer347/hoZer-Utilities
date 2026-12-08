using System.Collections.Generic;
using NUnit.Framework;


namespace hoZer
{
	sealed public class MinHeapTests
	{
		[Test]
		public void NewHeapIsEmpty()
		{
			MinHeap<string> heap = new();

			Assert.AreEqual(0, heap.Count);
		}

		[Test]
		public void CountFollowsPushesAndPops()
		{
			const int Pushed = 3;
			MinHeap<int> heap = new();

			for (int i = 0; i < Pushed; i++)
				heap.Push(i, i);

			Assert.AreEqual(Pushed, heap.Count);

			heap.Pop();

			Assert.AreEqual(Pushed - 1, heap.Count);
		}

		[Test]
		public void PopReturnsTheElementWithItsPriority()
		{
			const string Element = "item";
			const float Priority = 2.5f;
			MinHeap<string> heap = new();

			heap.Push(Element, Priority);
			(string element, float priority) = heap.Pop();

			Assert.AreEqual(Element, element);
			Assert.AreEqual(Priority, priority);
		}

		[Test]
		public void PopsInPriorityOrder()
		{
			const int Size = 20;
			const int Stride = 7;
			MinHeap<int> heap = new();
			List<int> popped = new();

			for (int i = 0; i < Size; i++)
				heap.Push(i, i * Stride % Size);

			while (heap.Count > 0)
				popped.Add((int)heap.Pop().priority);

			for (int i = 0; i < Size; i++)
				Assert.AreEqual(i, popped[i]);
		}

		[Test]
		public void LowestPriorityPopsFirstWhateverTheInsertOrder()
		{
			const string Low = "low";
			const string Mid = "mid";
			const string High = "high";
			MinHeap<string> heap = new();

			heap.Push(High, 3f);
			heap.Push(Low, 1f);
			heap.Push(Mid, 2f);

			Assert.AreEqual(Low, heap.Pop().element);
			Assert.AreEqual(Mid, heap.Pop().element);
			Assert.AreEqual(High, heap.Pop().element);
		}

		[Test]
		public void EqualPrioritiesAreAllKept()
		{
			const int Pushed = 4;
			const float Shared = 1f;
			MinHeap<int> heap = new();

			for (int i = 0; i < Pushed; i++)
				heap.Push(i, Shared);

			for (int i = 0; i < Pushed; i++)
				Assert.AreEqual(Shared, heap.Pop().priority);

			Assert.AreEqual(0, heap.Count);
		}

		[Test]
		public void PushAfterPopStillPopsLowestFirst()
		{
			const string First = "first";
			const string Second = "second";
			const string Third = "third";
			MinHeap<string> heap = new();

			heap.Push(Second, 5f);
			heap.Push(Third, 9f);
			heap.Pop();
			heap.Push(First, 1f);

			Assert.AreEqual(First, heap.Pop().element);
			Assert.AreEqual(Third, heap.Pop().element);
		}
	};
};
