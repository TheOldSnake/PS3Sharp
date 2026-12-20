using System.Text;

namespace PS3Sharp.Common
{
    internal class StringBuilderPool
    {
        private const int DefaultCapacity = 128;
        private readonly List<StringBuilder> _builders = [];
        private int _totalCreateCount;

        internal StringBuilder GetBuilder(int capacity = DefaultCapacity)
        {
            // Search for the smallest builder that satisfies the required capacity
            int bestIndex = -1;
            int bestCapacity = int.MaxValue;

            for (int i = 0; i < _builders.Count; i++)
            {
                int currentCapacity = _builders[i].Capacity;

                if (currentCapacity >= capacity && currentCapacity < bestCapacity)
                {
                    bestIndex = i;
                    bestCapacity = currentCapacity;
                }
            }

            if (bestIndex != -1)
            {
                StringBuilder builder = _builders[bestIndex];
                _builders.RemoveAt(bestIndex);
                return builder;
            }

            _totalCreateCount++;

            if (_totalCreateCount > 10000)
            {
                throw new InvalidOperationException($"Too many string builders requests!");
            }

            return new StringBuilder(capacity);
        }

        internal void ReturnBuilder(StringBuilder builder)
        {
            // Never allow double return
            if (_builders.Contains(builder))
            {
                throw new InvalidOperationException($"Builder already exists in pool");
            }

            builder.Clear();
            _builders.Add(builder);
        }
    }
}
