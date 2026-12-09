using System;
using System.Collections.Generic;
using System.Linq;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public sealed class PurchaseBridge
    {
        private readonly IStore _store;
        private readonly PurchaseTiming _timing;
        private readonly PurchaseFetches _fetches;
        private readonly Dictionary<string, double> _confirming = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly HashSet<string> _waiting = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _awaited = new HashSet<string>(StringComparer.Ordinal);
        private CatalogEntry _entry;
        private double _now;
        private double _lastConfirm = double.NegativeInfinity;
        private bool _started;

        public PurchaseBridge(IStore store, PurchaseRight right, PurchaseTiming timing)
        {
            if (!timing.Valid)
            {
                throw new ArgumentException("PurchaseBridge: a timing with no pauses", nameof(timing));
            }

            _store = store ?? throw new ArgumentNullException(nameof(store));
            Right = right ?? throw new ArgumentNullException(nameof(right));
            _timing = timing;
            _fetches = new PurchaseFetches(timing);
            _entry = Entry(CatalogStatus.Unavailable, null);
        }

        public event Action Delivered;

        public PurchaseRight Right { get; }

        public bool OfferOn { get; set; }

        public CatalogEntry Catalog => _entry;

        public OfferState Offer => Right.Offer(_entry, OfferOn);

        public double FetchDue => _fetches.Due;

        public void Start()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            _fetches.Fetched(_now);
            _store.Start(new[] { Right.Sku });
        }

        public void Resume()
        {
            if (_started)
            {
                _fetches.Ask(_now);
            }
        }

        public bool Buy()
        {
            if (!Right.Begin(_entry, OfferOn))
            {
                return false;
            }

            _store.Buy(Right.Sku);
            return true;
        }

        public void Tick(double deltaSeconds)
        {
            _now += deltaSeconds > 0 ? deltaSeconds : 0;
            foreach (StoreEvent storeEvent in _store.TakeEvents())
            {
                On(storeEvent);
            }

            Watch();
            if (_started && _now >= _fetches.Due)
            {
                _fetches.Fetched(_now);
                _store.Refresh();
            }
        }

        private static Verification Verify(OrderCheck check)
        {
            return check == OrderCheck.Verified ? Verification.Verified : check == OrderCheck.Failed ? Verification.Failed : Verification.Unknown;
        }

        private void On(StoreEvent e)
        {
            switch (e.Kind)
            {
                case StoreEventKind.Unavailable:
                    _entry = Entry(CatalogStatus.Unavailable, null);
                    if (e.Retryable && _started)
                    {
                        _fetches.FetchFailed(_now);
                    }

                    break;
                case StoreEventKind.Products:
                    OnProducts(e);
                    break;
                case StoreEventKind.ProductsFailed:
                    if (e.Skus.Contains(Right.Sku))
                    {
                        _entry = Entry(CatalogStatus.Unavailable, null);
                    }

                    break;
                case StoreEventKind.Purchases:
                    _fetches.ListCame();
                    OnPurchases(e.Snapshot);
                    break;
                case StoreEventKind.PurchasesFailed:
                    if (e.Retryable && _started)
                    {
                        _fetches.FetchFailed(_now);
                    }

                    break;
                case StoreEventKind.Connected:
                    break;
                default:
                    OnPurchase(e);
                    break;
            }
        }

        private void OnPurchase(StoreEvent e)
        {
            switch (e.Kind)
            {
                case StoreEventKind.Paid:
                    if (e.Order.Sku == Right.Sku)
                    {
                        Deliver(e.Order.OrderRef, PurchaseStatus.Paid, e.Order.Check);
                    }

                    break;
                case StoreEventKind.AwaitingPayment when e.Sku == Right.Sku:
                    Apply(PurchaseStatus.AwaitingPayment, null, OrderCheck.None);
                    Resume();
                    break;
                case StoreEventKind.Cancelled when e.Sku == Right.Sku:
                    Apply(PurchaseStatus.Cancelled, null, OrderCheck.None);
                    break;
                case StoreEventKind.Failed when e.Sku == Right.Sku:
                    Apply(PurchaseStatus.Failed, null, OrderCheck.None);
                    if (e.Failure == PurchaseFailure.AlreadyOwned)
                    {
                        Resume();
                    }

                    break;
                case StoreEventKind.Confirmed:
                    Answer(e.OrderRef, ConfirmStatus.Confirmed);
                    break;
                case StoreEventKind.AlreadyConfirmed:
                    Answer(e.OrderRef, ConfirmStatus.AlreadyConfirmed);
                    break;
                case StoreEventKind.ConfirmFailed:
                    OnConfirmFailed(e);
                    break;
            }
        }

        private void OnProducts(StoreEvent e)
        {
            if (e.Skus.Contains(Right.Sku))
            {
                _entry = Entry(CatalogStatus.NoProduct, null);
            }

            foreach (StoreProduct product in e.Products.Where(p => p.Sku == Right.Sku))
            {
                _entry = product.Available ? Entry(CatalogStatus.Available, product.Price) : Entry(CatalogStatus.Unavailable, null);
            }
        }

        private void OnPurchases(StoreSnapshot snapshot)
        {
            SnapshotItem item = snapshot.Of(Right.Sku);
            bool pending = item.State == SkuState.AwaitingPayment;
            if (item.State == SkuState.Unconfirmed)
            {
                Deliver(item.OrderRef, PurchaseStatus.Paid, item.Check);
            }
            else if (item.State == SkuState.Owned)
            {
                Deliver(item.OrderRef, PurchaseStatus.Confirmed, item.Check);
            }

            foreach (string order in _awaited.Where(o => !pending || o != item.OrderRef).ToList())
            {
                _awaited.Remove(order);
                Apply(PurchaseStatus.Cancelled, order, OrderCheck.None);
            }

            if (pending)
            {
                Apply(PurchaseStatus.AwaitingPayment, item.OrderRef, item.Check);
                if (item.OrderRef != null)
                {
                    _awaited.Add(item.OrderRef);
                }
            }
            else if (Right.Awaiting)
            {
                Apply(PurchaseStatus.Cancelled, null, OrderCheck.None);
            }

            _waiting.RemoveWhere(order => item.State != SkuState.Unconfirmed || item.OrderRef != order);
            Settled();
        }

        private void Deliver(string order, PurchaseStatus status, OrderCheck check)
        {
            if (order != null)
            {
                _awaited.Remove(order);
            }

            PurchaseStep step = Apply(status, order, check);
            if (step.Outcome == PurchaseOutcome.Granted)
            {
                Delivered?.Invoke();
            }

            if (step.Outcome == PurchaseOutcome.NotWritten)
            {
                _waiting.Add(order);
                Failed();
            }

            if (step.Confirm != null)
            {
                _waiting.Add(step.Confirm);
                Confirm(step.Confirm);
            }
        }

        private PurchaseStep Apply(PurchaseStatus status, string order, OrderCheck check)
        {
            return Right.Apply(new PurchaseResult(Right.Profile, Right.Sku, status, order, Verify(check)));
        }

        private void Confirm(string order)
        {
            if (_confirming.TryGetValue(order, out double sent) && _now - sent < _timing.AnswerWaitSeconds)
            {
                return;
            }

            _confirming[order] = _now;
            _lastConfirm = _now;
            _store.Confirm(order);
        }

        private void Answer(string order, ConfirmStatus status)
        {
            if (order == null)
            {
                return;
            }

            _confirming.Remove(order);
            Right.Confirmed(order, status);
            _waiting.Remove(order);
            Settled();
        }

        private void OnConfirmFailed(StoreEvent e)
        {
            if (e.OrderRef == null)
            {
                return;
            }

            _confirming.Remove(e.OrderRef);
            Right.Confirmed(e.OrderRef, ConfirmStatus.TemporaryError);
            if (e.Retryable)
            {
                Failed();
                return;
            }

            _waiting.Remove(e.OrderRef);
            Settled();
        }

        private void Failed()
        {
            if (_started)
            {
                _fetches.OrderFailed(_now);
            }
        }

        private void Settled()
        {
            if (_waiting.Count == 0)
            {
                _fetches.NothingWaits();
            }
        }

        private void Watch()
        {
            if (_started && _waiting.Count > 0 && !_fetches.Asked && _now - Math.Max(_fetches.Last, _lastConfirm) >= _timing.AnswerWaitSeconds)
            {
                Failed();
            }
        }

        private CatalogEntry Entry(CatalogStatus status, string price)
        {
            return new CatalogEntry(Right.Profile, Right.Sku, status, price);
        }
    }
}
