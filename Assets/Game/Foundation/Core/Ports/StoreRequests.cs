using System;
using System.Collections.Generic;

namespace LiquidSort.Foundation.Ports
{
    public sealed class StoreRequests
    {
        private readonly double _confirmLimit;
        private readonly double _buyLimit;
        private readonly Dictionary<string, double> _confirms = new Dictionary<string, double>(StringComparer.Ordinal);
        private double _buySince;

        public StoreRequests(double confirmLimit, double buyLimit)
        {
            if (confirmLimit <= 0 || buyLimit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(confirmLimit), "limits are positive");
            }

            _confirmLimit = confirmLimit;
            _buyLimit = buyLimit;
        }

        public string Buying { get; private set; }

        public int ConfirmsUnderWay => _confirms.Count;

        public bool ConfirmUnderWay(string orderRef)
        {
            return orderRef != null && _confirms.ContainsKey(orderRef);
        }

        public bool SendConfirm(string orderRef, double now)
        {
            if (orderRef == null || _confirms.ContainsKey(orderRef))
            {
                return false;
            }

            _confirms[orderRef] = now;
            return true;
        }

        public bool ConfirmAnswered(string orderRef)
        {
            return orderRef != null && _confirms.Remove(orderRef);
        }

        public string OnlyConfirm()
        {
            if (_confirms.Count != 1)
            {
                return null;
            }

            foreach (var orderRef in _confirms.Keys)
            {
                return orderRef;
            }

            return null;
        }

        public IReadOnlyList<string> ConfirmsPastLimit(double now)
        {
            var late = new List<(string Ref, double Since)>();
            foreach (var pair in _confirms)
            {
                if (now - pair.Value >= _confirmLimit)
                {
                    late.Add((pair.Key, pair.Value));
                }
            }

            late.Sort((a, b) => a.Since.CompareTo(b.Since));
            var given = new List<string>(late.Count);
            foreach (var (orderRef, _) in late)
            {
                _confirms.Remove(orderRef);
                given.Add(orderRef);
            }

            return given;
        }

        public IReadOnlyList<string> DropConfirms()
        {
            var all = new List<string>(_confirms.Keys);
            _confirms.Clear();
            return all;
        }

        public bool SendBuy(string sku, double now)
        {
            if (Buying != null)
            {
                return false;
            }

            Buying = sku;
            _buySince = now;
            return true;
        }

        public bool BuyAnswered(string sku)
        {
            if (Buying == null || sku != Buying)
            {
                return false;
            }

            Buying = null;
            return true;
        }

        public string BuyPastLimit(double now)
        {
            if (Buying == null || now - _buySince < _buyLimit)
            {
                return null;
            }

            return DropBuy();
        }

        public string DropBuy()
        {
            var sku = Buying;
            Buying = null;
            return sku;
        }
    }
}
