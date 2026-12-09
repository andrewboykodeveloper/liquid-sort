using System;
using System.Collections.Generic;

namespace LiquidSort.Foundation.Ports
{
    public interface IStore
    {
        void Start(IReadOnlyList<string> skus);

        void Refresh();

        void Buy(string sku, string profileTag = null);

        void Confirm(string orderRef);

        IReadOnlyList<StoreEvent> TakeEvents();
    }

    public enum StoreEventKind
    {
        Connected,

        Unavailable,

        Products,

        ProductsFailed,

        Purchases,

        PurchasesFailed,

        Paid,

        AwaitingPayment,

        Cancelled,

        Failed,

        Confirmed,

        AlreadyConfirmed,

        ConfirmFailed,
    }

    public enum PurchaseFailure
    {
        Unknown,

        StoreUnavailable,

        ProductUnavailable,

        AlreadyOwned,

        Busy,
    }

    public enum OrderCheck
    {
        Verified,

        NoKey,

        Failed,

        None,
    }

    public enum SkuState
    {
        Absent,

        AwaitingPayment,

        Unconfirmed,

        Owned,
    }

    public enum Entitlement
    {
        Owned,

        Revoked,

        Unknown,
    }

    public sealed class StoreProduct
    {
        public StoreProduct(string sku, string price, string currencyCode, decimal amount, bool available)
        {
            Sku = sku;
            Price = price;
            CurrencyCode = currencyCode;
            Amount = amount;
            Available = available;
        }

        public string Sku { get; }

        public string Price { get; }

        public string CurrencyCode { get; }

        public decimal Amount { get; }

        public bool Available { get; }
    }

    public sealed class StoreOrder
    {
        public StoreOrder(string orderRef, string sku, OrderCheck check, string problem, string profileTag, bool redelivered)
        {
            OrderRef = orderRef;
            Sku = sku;
            Check = check;
            Problem = problem;
            ProfileTag = profileTag;
            Redelivered = redelivered;
        }

        public string OrderRef { get; }

        public string Sku { get; }

        public OrderCheck Check { get; }

        public string Problem { get; }

        public string ProfileTag { get; }

        public bool Redelivered { get; }
    }

    public sealed class SnapshotItem
    {
        public SnapshotItem(string sku, SkuState state, string orderRef, OrderCheck check)
        {
            Sku = sku;
            State = state;
            OrderRef = orderRef;
            Check = check;
        }

        public string Sku { get; }

        public SkuState State { get; }

        public string OrderRef { get; }

        public OrderCheck Check { get; }
    }

    public sealed class StoreSnapshot
    {
        private readonly Dictionary<string, SnapshotItem> _items = new Dictionary<string, SnapshotItem>(StringComparer.Ordinal);

        public StoreSnapshot(IEnumerable<SnapshotItem> items)
        {
            foreach (var item in items)
            {
                if (!_items.TryGetValue(item.Sku, out var known) || item.State > known.State)
                {
                    _items[item.Sku] = item;
                }
            }
        }

        public IReadOnlyCollection<SnapshotItem> Items => _items.Values;

        public SnapshotItem Of(string sku)
        {
            return _items.TryGetValue(sku, out var item) ? item : new SnapshotItem(sku, SkuState.Absent, null, OrderCheck.None);
        }

        public Entitlement EntitlementOf(string sku)
        {
            var item = Of(sku);
            return (item.State == SkuState.Owned || item.State == SkuState.Unconfirmed) && item.Check == OrderCheck.Verified
                ? Entitlement.Owned
                : Entitlement.Unknown;
        }
    }

    public sealed class StoreEvent
    {
        private StoreEvent(StoreEventKind kind)
        {
            Kind = kind;
            Products = Array.Empty<StoreProduct>();
            Skus = Array.Empty<string>();
        }

        public StoreEventKind Kind { get; }

        public string Sku { get; private set; }

        public StoreOrder Order { get; private set; }

        public string OrderRef { get; private set; }

        public IReadOnlyList<StoreProduct> Products { get; private set; }

        public IReadOnlyList<string> Skus { get; private set; }

        public StoreSnapshot Snapshot { get; private set; }

        public PurchaseFailure Failure { get; private set; }

        public bool Retryable { get; private set; }

        public string Reason { get; private set; }

        public static StoreEvent Connected()
        {
            return new StoreEvent(StoreEventKind.Connected);
        }

        public static StoreEvent Unavailable(string reason, bool retryable)
        {
            return new StoreEvent(StoreEventKind.Unavailable) { Reason = reason, Retryable = retryable };
        }

        public static StoreEvent ProductsOf(IReadOnlyList<StoreProduct> products, IReadOnlyList<string> notFound)
        {
            return new StoreEvent(StoreEventKind.Products)
            {
                Products = products ?? Array.Empty<StoreProduct>(), Skus = notFound ?? Array.Empty<string>(),
            };
        }

        public static StoreEvent ProductsFailed(IReadOnlyList<string> skus, string reason)
        {
            return new StoreEvent(StoreEventKind.ProductsFailed) { Skus = skus ?? Array.Empty<string>(), Reason = reason, Retryable = true };
        }

        public static StoreEvent PurchasesOf(StoreSnapshot snapshot)
        {
            return new StoreEvent(StoreEventKind.Purchases) { Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot)) };
        }

        public static StoreEvent PurchasesFailed(string reason)
        {
            return new StoreEvent(StoreEventKind.PurchasesFailed) { Reason = reason, Retryable = true };
        }

        public static StoreEvent Paid(StoreOrder order)
        {
            return new StoreEvent(StoreEventKind.Paid) { Order = order ?? throw new ArgumentNullException(nameof(order)), Sku = order.Sku };
        }

        public static StoreEvent AwaitingPayment(string sku)
        {
            return new StoreEvent(StoreEventKind.AwaitingPayment) { Sku = sku };
        }

        public static StoreEvent Cancelled(string sku)
        {
            return new StoreEvent(StoreEventKind.Cancelled) { Sku = sku };
        }

        public static StoreEvent Failed(string sku, PurchaseFailure failure, string reason, bool retryable)
        {
            return new StoreEvent(StoreEventKind.Failed) { Sku = sku, Failure = failure, Reason = reason, Retryable = retryable };
        }

        public static StoreEvent Confirmed(string orderRef)
        {
            return new StoreEvent(StoreEventKind.Confirmed) { OrderRef = orderRef };
        }

        public static StoreEvent AlreadyConfirmed(string orderRef)
        {
            return new StoreEvent(StoreEventKind.AlreadyConfirmed) { OrderRef = orderRef };
        }

        public static StoreEvent ConfirmFailed(string orderRef, string reason, bool retryable)
        {
            return new StoreEvent(StoreEventKind.ConfirmFailed) { OrderRef = orderRef, Reason = reason, Retryable = retryable };
        }
    }

    public sealed class NoStore : IStore
    {
        private readonly string _reason;
        private readonly List<StoreEvent> _events = new List<StoreEvent>();

        public NoStore(string reason)
        {
            _reason = reason;
        }

        public void Start(IReadOnlyList<string> skus)
        {
            _events.Add(StoreEvent.Unavailable(_reason, retryable: false));
        }

        public void Refresh()
        {
            _events.Add(StoreEvent.Unavailable(_reason, retryable: false));
        }

        public void Buy(string sku, string profileTag = null)
        {
            _events.Add(StoreEvent.Failed(sku, PurchaseFailure.StoreUnavailable, _reason, retryable: false));
        }

        public void Confirm(string orderRef)
        {
            _events.Add(StoreEvent.ConfirmFailed(orderRef, _reason, retryable: false));
        }

        public IReadOnlyList<StoreEvent> TakeEvents()
        {
            return Take(_events);
        }

        internal static IReadOnlyList<StoreEvent> Take(List<StoreEvent> events)
        {
            if (events.Count == 0)
            {
                return Array.Empty<StoreEvent>();
            }

            var taken = events.ToArray();
            events.Clear();
            return taken;
        }
    }

    public sealed class FakeStore : IStore
    {
        private readonly List<StoreEvent> _events = new List<StoreEvent>();

        public List<string> Skus { get; } = new List<string>();

        public int Starts { get; private set; }

        public int Refreshes { get; private set; }

        public List<(string Sku, string ProfileTag)> Buys { get; } = new List<(string, string)>();

        public List<string> Confirms { get; } = new List<string>();

        public void Start(IReadOnlyList<string> skus)
        {
            Starts++;
            Skus.AddRange(skus);
        }

        public void Refresh()
        {
            Refreshes++;
        }

        public void Buy(string sku, string profileTag = null)
        {
            Buys.Add((sku, profileTag));
        }

        public void Confirm(string orderRef)
        {
            Confirms.Add(orderRef);
        }

        public void Push(StoreEvent storeEvent)
        {
            _events.Add(storeEvent);
        }

        public IReadOnlyList<StoreEvent> TakeEvents()
        {
            return NoStore.Take(_events);
        }
    }
}
