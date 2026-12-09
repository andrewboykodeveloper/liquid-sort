using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LiquidSort.Core
{
    internal enum OrderState
    {
        Granted,
        Confirmed,
        Revoked,
    }

    internal sealed class PurchaseJournal
    {
        private const string ProfileField = "profile=";
        private const string SkuField = "sku=";
        private const string OrderField = "order=";
        private const string RestoredField = "restored=";

        private readonly SortedDictionary<string, Holding> _orders;
        private readonly SortedSet<string> _restored;
        private bool? _owned;

        private PurchaseJournal(SortedDictionary<string, Holding> orders, SortedSet<string> restored)
        {
            _orders = orders;
            _restored = restored;
        }

        public bool Owned => _owned ??= _restored.Count > 0 || _orders.Values.Any(o => o.State != OrderState.Revoked);

        public IReadOnlyList<string> Unconfirmed => _orders.Where(o => o.Value.State == OrderState.Granted).Select(o => o.Key).ToList();

        public static PurchaseJournal Empty()
        {
            return new PurchaseJournal(new SortedDictionary<string, Holding>(StringComparer.Ordinal), new SortedSet<string>(StringComparer.Ordinal));
        }

        public static bool TryParse(string payload, string profile, string sku, out PurchaseJournal journal)
        {
            journal = null;
            string[] lines = payload.Replace("\r", string.Empty).Split('\n');
            if (lines.Length < 2 || lines[0] != ProfileField + profile || lines[1] != SkuField + sku)
            {
                return false;
            }

            PurchaseJournal read = Empty();
            for (int i = 2; i < lines.Length; i++)
            {
                if (i == lines.Length - 1 && lines[i].Length == 0)
                {
                    break;
                }

                if (!read.TryRead(lines[i]))
                {
                    return false;
                }
            }

            journal = read;
            return true;
        }

        public bool TryGet(string order, out OrderState state)
        {
            bool known = _orders.TryGetValue(order, out Holding holding);
            state = holding.State;
            return known;
        }

        public bool Holds(string context)
        {
            string key = context ?? string.Empty;
            return _restored.Contains(key) || _orders.Values.Any(o => o.State != OrderState.Revoked && o.Context == key);
        }

        public PurchaseJournal WithOrder(string order, OrderState state, string context)
        {
            PurchaseJournal next = Copy();
            next._orders[order] = new Holding(state, context ?? string.Empty);
            return next;
        }

        public PurchaseJournal Confirming(string order)
        {
            PurchaseJournal next = Copy();
            next._orders[order] = new Holding(OrderState.Confirmed, _orders[order].Context);
            return next;
        }

        public PurchaseJournal Restoring(string context)
        {
            PurchaseJournal next = Copy();
            next._restored.Add(context ?? string.Empty);
            return next;
        }

        public PurchaseJournal Revoking(string context)
        {
            PurchaseJournal next = Copy();
            foreach (KeyValuePair<string, Holding> order in _orders.Where(o => o.Value.Context == context))
            {
                next._orders[order.Key] = new Holding(OrderState.Revoked, context);
            }

            next._restored.Remove(context);
            return next;
        }

        public string Text(string profile, string sku)
        {
            var text = new StringBuilder();
            text.Append(ProfileField).Append(profile).Append('\n');
            text.Append(SkuField).Append(sku).Append('\n');
            foreach (KeyValuePair<string, Holding> order in _orders)
            {
                text.Append(OrderField).Append(order.Key).Append(',').Append(StateText(order.Value.State)).Append(',').Append(order.Value.Context).Append('\n');
            }

            foreach (string context in _restored)
            {
                text.Append(RestoredField).Append(context).Append('\n');
            }

            return text.ToString();
        }

        private static string StateText(OrderState state)
        {
            return state == OrderState.Granted ? "granted" : state == OrderState.Confirmed ? "confirmed" : "revoked";
        }

        private static bool TryState(string text, out OrderState state)
        {
            for (state = OrderState.Granted; state <= OrderState.Revoked; state++)
            {
                if (StateText(state) == text)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsContext(string text)
        {
            return text.Length == 0 || PurchaseRight.IsName(text);
        }

        private PurchaseJournal Copy()
        {
            return new PurchaseJournal(new SortedDictionary<string, Holding>(_orders, StringComparer.Ordinal), new SortedSet<string>(_restored, StringComparer.Ordinal));
        }

        private bool TryRead(string line)
        {
            if (line.StartsWith(RestoredField, StringComparison.Ordinal))
            {
                string context = line.Substring(RestoredField.Length);
                return IsContext(context) && _restored.Add(context);
            }

            if (!line.StartsWith(OrderField, StringComparison.Ordinal))
            {
                return false;
            }

            string[] parts = line.Substring(OrderField.Length).Split(',');
            if (parts.Length != 3 || !PurchaseRight.IsName(parts[0]) || _orders.ContainsKey(parts[0]) || !TryState(parts[1], out OrderState state) || !IsContext(parts[2]))
            {
                return false;
            }

            _orders[parts[0]] = new Holding(state, parts[2]);
            return true;
        }

        private readonly struct Holding
        {
            public Holding(OrderState state, string context)
            {
                State = state;
                Context = context;
            }

            public OrderState State { get; }

            public string Context { get; }
        }
    }
}
