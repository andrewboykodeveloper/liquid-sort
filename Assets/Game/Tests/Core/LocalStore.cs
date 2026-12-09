using System;
using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;

namespace LiquidSort.Core.Tests
{
    internal sealed class LocalStore
    {
        public const string Sku = "fixture.candle_shop";
        public const string Price = "USD 0.99";

        private readonly List<Order> _orders = new List<Order>();

        private enum State
        {
            Awaiting,
            Paid,
            Acknowledged,
            CalledOff,
            Refunded,
        }

        public CatalogStatus Catalog { get; set; } = CatalogStatus.Available;

        public bool Online { get; set; } = true;

        public bool Partial { get; set; }

        public string Context { get; set; } = "fixture-account-a";

        public int FailingConfirms { get; set; }

        public int Confirms { get; private set; }

        public CatalogEntry Entry()
        {
            CatalogStatus status = Online ? Catalog : CatalogStatus.Unavailable;
            return new CatalogEntry(StoreSource.Fixture, Sku, status, status == CatalogStatus.Available ? Price : null);
        }

        public PurchaseResult Buy(PurchaseStatus end)
        {
            switch (end)
            {
                case PurchaseStatus.Paid:
                    return Paid(Add(State.Paid));
                case PurchaseStatus.AwaitingPayment:
                    return Result(PurchaseStatus.AwaitingPayment, Add(State.Awaiting).Name);
                case PurchaseStatus.Cancelled:
                case PurchaseStatus.Declined:
                case PurchaseStatus.Failed:
                    return Result(end, null);
                default:
                    throw new ArgumentOutOfRangeException(nameof(end));
            }
        }

        public PurchaseResult Settle(string order, bool paid)
        {
            Order o = Find(order);
            o.State = paid ? State.Paid : State.CalledOff;
            return paid ? Paid(o) : Result(PurchaseStatus.Cancelled, o.Name);
        }

        public ConfirmStatus Confirm(string order)
        {
            Confirms++;
            Order o = Find(order);
            if (FailingConfirms > 0)
            {
                FailingConfirms--;
                return ConfirmStatus.TemporaryError;
            }

            if (o.State == State.Acknowledged)
            {
                return ConfirmStatus.AlreadyConfirmed;
            }

            o.State = State.Acknowledged;
            return ConfirmStatus.Confirmed;
        }

        public List<PurchaseResult> Deliveries()
        {
            var results = new List<PurchaseResult>();
            if (!Online)
            {
                return results;
            }

            foreach (Order o in _orders.Where(o => o.Context == Context))
            {
                switch (o.State)
                {
                    case State.Awaiting:
                        results.Add(Result(PurchaseStatus.AwaitingPayment, o.Name));
                        break;
                    case State.Paid:
                        results.Add(Paid(o));
                        break;
                    case State.Acknowledged:
                        results.Add(new PurchaseResult(StoreSource.Fixture, Sku, PurchaseStatus.Confirmed, o.Name, Verification.Verified, o.Context));
                        break;
                }
            }

            return results;
        }

        public PurchaseSnapshot Snapshot()
        {
            if (!Online)
            {
                return new PurchaseSnapshot(StoreSource.Fixture, Sku, Ownership.Unknown, false, null);
            }

            List<Order> mine = _orders.Where(o => o.Context == Context).ToList();
            Ownership ownership = mine.Any(o => o.State == State.Paid || o.State == State.Acknowledged) ? Ownership.Owned
                : mine.Any(o => o.State == State.Refunded) ? Ownership.Revoked
                : Ownership.Unknown;
            return new PurchaseSnapshot(StoreSource.Fixture, Sku, ownership, !Partial, Context);
        }

        public void Refund(string order)
        {
            Find(order).State = State.Refunded;
        }

        public bool Acknowledged(string order)
        {
            return Find(order).State == State.Acknowledged;
        }

        private Order Add(State state)
        {
            var order = new Order { Name = "fixture-order-" + (_orders.Count + 1), State = state, Context = Context };
            _orders.Add(order);
            return order;
        }

        private Order Find(string name)
        {
            return _orders.Single(o => o.Name == name);
        }

        private PurchaseResult Paid(Order order)
        {
            return new PurchaseResult(StoreSource.Fixture, Sku, PurchaseStatus.Paid, order.Name, Verification.Verified, order.Context);
        }

        private PurchaseResult Result(PurchaseStatus status, string order)
        {
            return new PurchaseResult(StoreSource.Fixture, Sku, status, order, Verification.Unknown, Context);
        }

        private sealed class Order
        {
            public string Name;
            public State State;
            public string Context;
        }
    }
}
