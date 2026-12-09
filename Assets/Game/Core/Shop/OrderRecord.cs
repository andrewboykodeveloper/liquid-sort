using System.Collections.Generic;

namespace LiquidSort.Core
{
    public sealed class OrderRecord
    {
        private readonly int[] _stars;

        public OrderRecord(string orderId, int revision, IReadOnlyList<int> stars)
        {
            OrderId = orderId;
            Revision = revision;
            _stars = new int[stars == null ? 0 : stars.Count];
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i] = stars[i];
            }
        }

        public string OrderId { get; }

        public int Revision { get; }

        public IReadOnlyList<int> Stars => _stars;

        public bool Rated => _stars.Length == PotionOrder.BatchCount && System.Array.IndexOf(_stars, 0) < 0;

        public int Total
        {
            get
            {
                if (!Rated)
                {
                    return 0;
                }

                int sum = 0;
                foreach (int s in _stars)
                {
                    sum += s;
                }

                return sum;
            }
        }

        public bool Is(string orderId, int revision)
        {
            return OrderId == orderId && Revision == revision;
        }
    }
}
