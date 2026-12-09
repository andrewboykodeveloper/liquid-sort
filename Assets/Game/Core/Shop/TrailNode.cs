using System.Collections.Generic;

namespace LiquidSort.Core
{
    public sealed class TrailNode
    {
        private static readonly int[] None = new int[0];

        public TrailNode(int number)
        {
            Number = number;
            Stars = None;
        }

        public int Number { get; }

        public string OrderId { get; internal set; }

        public int Revision { get; internal set; }

        public TrailState State { get; internal set; }

        public int Total { get; internal set; }

        public IReadOnlyList<int> Stars { get; internal set; }

        public int Brew { get; internal set; }

        public bool Open => State == TrailState.Done || State == TrailState.Unscored;

        internal void Clear()
        {
            Total = 0;
            Stars = None;
            Brew = 0;
        }
    }
}
