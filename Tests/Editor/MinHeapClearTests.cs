using NUnit.Framework;


namespace hoZer
{
	sealed public class MinHeapClearTests
	{
		[Test]
		public void ClearEmptiesTheHeap()
		{
			MinHeap<int> heap = new();

			heap.Push(1, 1f);
			heap.Push(2, 2f);
			heap.Clear();

			Assert.AreEqual(0, heap.Count);
		}

		[Test]
		public void AClearedHeapPopsOnlyWhatIsPushedAfter()
		{
			const int Late = 7;
			MinHeap<int> heap = new();

			heap.Push(1, 1f);
			heap.Clear();
			heap.Push(Late, 5f);

			Assert.AreEqual(Late, heap.Pop().element);
			Assert.AreEqual(0, heap.Count);
		}
	};
};
