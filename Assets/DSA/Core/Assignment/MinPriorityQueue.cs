using System;
using System.Collections.Generic;

namespace FrontierDispatch.Core
{
    // Assignment Phase 3. Implement as a binary min-heap.

    /// <summary>
    /// A minimum-priority queue implemented as a binary min-heap.
    ///
    /// Items with lower integer priority values should be returned before
    /// items with higher priority values.
    /// </summary>
    public sealed class MinPriorityQueue<T>
    {
        // Array-backed binary min-heap where the root at index 0 always holds the minimum priority
        private readonly List<Entry> _heap = new List<Entry>();

        /// <summary>
        /// Number of items currently stored in the queue.
        /// </summary>
        public int Count => _heap.Count;

        /// <summary>
        /// Adds an item with the supplied priority.
        /// Lower priority values are removed before higher priority values.
        /// </summary>
        public void Enqueue(T item, int priority)
        {
            // Append to the end and bubble up to restore the min-heap property
            _heap.Add(new Entry(item, priority));
            SiftUp(_heap.Count - 1);
        }

        /// <summary>
        /// Returns the minimum-priority item without removing it.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the queue is empty.
        /// </exception>
        public T Peek()
        {
            if (_heap.Count == 0)
                throw new InvalidOperationException("Queue is empty");

            return _heap[0].Item;
        }

        /// <summary>
        /// Removes and returns the minimum-priority item.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the queue is empty.
        /// </exception>
        public T Dequeue()
        {
            if (_heap.Count == 0)
                throw new InvalidOperationException("Queue is empty");

            var root = _heap[0];

            // Move the last element to the root and remove the old root from the end
            Swap(0, _heap.Count - 1);
            _heap.RemoveAt(_heap.Count - 1);

            // Push the new root down until the min-heap invariant is restored
            if (_heap.Count > 0)
                SiftDown(0);

            return root.Item;
        }

        private static int ParentIndex(int index) => (index - 1) / 2;

        private static int LeftChildIndex(int index) => 2 * index + 1;

        private static int RightChildIndex(int index) => 2 * index + 2;

        // Moves an element up the tree while its priority is smaller than its parent's
        private void SiftUp(int index)
        {
            while (index > 0)
            {
                var parentIndex = ParentIndex(index);

                if (_heap[index].Priority >= _heap[parentIndex].Priority)
                    break;

                Swap(index, parentIndex);
                index = parentIndex;
            }
        }

        // Moves an element down the tree by swapping with its smallest child until valid
        private void SiftDown(int index)
        {
            while (true)
            {
                var leftChildIndex = LeftChildIndex(index);
                var rightChildIndex = RightChildIndex(index);
                var smallestIndex = index;

                // Find the smallest priority among the current node and its existing children
                if (leftChildIndex < _heap.Count && _heap[leftChildIndex].Priority < _heap[smallestIndex].Priority)
                    smallestIndex = leftChildIndex;

                if (rightChildIndex < _heap.Count && _heap[rightChildIndex].Priority < _heap[smallestIndex].Priority)
                    smallestIndex = rightChildIndex;

                // Stop if the current node is already smaller than both children
                if (smallestIndex == index)
                    break;

                Swap(index, smallestIndex);
                index = smallestIndex;
            }
        }

        private void Swap(int a, int b)
        {
            Entry temp = _heap[a];
            _heap[a] = _heap[b];
            _heap[b] = temp;
        }

        /// <summary>
        /// Stores one item together with the priority used by the heap.
        /// </summary>
        private readonly struct Entry
        {
            public Entry(T item, int priority)
            {
                Item = item;
                Priority = priority;
            }

            public T Item { get; }
            public int Priority { get; }
        }
    }
}