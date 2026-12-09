using System;

namespace LiquidSort.Core
{
    internal sealed class PurchaseFetches
    {
        private readonly PurchaseTiming _timing;
        private int _fetchFailures;
        private int _orderFailures;

        public PurchaseFetches(PurchaseTiming timing)
        {
            _timing = timing;
        }

        public double Last { get; private set; } = double.NegativeInfinity;

        public double Due { get; private set; } = double.PositiveInfinity;

        public bool Asked => !double.IsPositiveInfinity(Due);

        public void Fetched(double now)
        {
            Last = now;
            Due = double.PositiveInfinity;
        }

        public void Ask(double now)
        {
            double pause = _timing.PauseAfter(Math.Max(_fetchFailures, _orderFailures));
            Due = Math.Min(Due, Math.Max(now, Last + pause));
        }

        public void FetchFailed(double now)
        {
            _fetchFailures++;
            Ask(now);
        }

        public void OrderFailed(double now)
        {
            _orderFailures++;
            Ask(now);
        }

        public void ListCame()
        {
            _fetchFailures = 0;
        }

        public void NothingWaits()
        {
            _orderFailures = 0;
        }
    }
}
