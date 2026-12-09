using System;
using System.Collections.Generic;
using System.Text;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public sealed class PurchaseRight
    {
        public const string StoreKey = "purchase-right";
        public const string FixtureKey = "purchase-right-fixture";
        public const string DamagedSuffix = "-damaged";
        public const string FixturePrefix = "fixture.";
        public const int MaxName = 128;

        private readonly PurchaseJournalFile _file;
        private readonly HashSet<string> _awaited = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _unwritten = new HashSet<string>(StringComparer.Ordinal);
        private PurchaseJournal _journal;
        private bool _busy;
        private bool _awaitingUnnamed;

        public PurchaseRight(ISaveStorage storage, StoreSource profile, string sku)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (profile != StoreSource.Store && profile != StoreSource.Fixture)
            {
                throw new ArgumentOutOfRangeException(nameof(profile));
            }

            if (!IsName(sku))
            {
                throw new ArgumentException("PurchaseRight: no product", nameof(sku));
            }

            if (sku.StartsWith(FixturePrefix, StringComparison.Ordinal) != (profile == StoreSource.Fixture))
            {
                throw new ArgumentException("PurchaseRight: a fixture's product goes with the fixture's profile, and with no other", nameof(sku));
            }

            Profile = profile;
            Sku = sku;
            Key = profile == StoreSource.Fixture ? FixtureKey : StoreKey;
            _file = new PurchaseJournalFile(storage, Key, profile == StoreSource.Fixture ? "fixture" : "store", sku);
            _journal = _file.Load();
        }

        public StoreSource Profile { get; }

        public string Sku { get; }

        public string Key { get; }

        public bool Owned => _journal.Owned;

        public bool Awaiting => _awaited.Count > 0 || _awaitingUnnamed;

        public IReadOnlyList<string> Unconfirmed => _journal.Unconfirmed;

        public string LoadProblem => _file.LoadProblem;

        public string WriteProblem => _file.WriteProblem;

        public static bool IsName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxName)
            {
                return false;
            }

            foreach (char c in name)
            {
                bool letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!letter && c != '.' && c != '_' && c != '-' && c != ':' && c != '+' && c != '/' && c != '=')
                {
                    return false;
                }
            }

            return true;
        }

        public override string ToString()
        {
            var text = new StringBuilder("right: ");
            text.Append(Owned ? "owned" : "not owned").Append(", ").Append(Unconfirmed.Count).Append(" to confirm");
            if (Awaiting)
            {
                text.Append(", a payment awaited");
            }

            if (_unwritten.Count > 0)
            {
                text.Append(", a paid order not written");
            }

            return text.ToString();
        }

        public OfferState Offer(CatalogEntry entry, bool offerOn)
        {
            if (Owned)
            {
                return OfferState.Owned;
            }

            if (Awaiting)
            {
                return OfferState.Awaiting;
            }

            if (_unwritten.Count > 0)
            {
                return OfferState.Delivering;
            }

            if (_busy)
            {
                return OfferState.Busy;
            }

            if (!offerOn || !Mine(entry.Source, entry.Sku) || entry.Status == CatalogStatus.NoProduct)
            {
                return OfferState.Hidden;
            }

            bool priced = entry.Status == CatalogStatus.Available && !string.IsNullOrWhiteSpace(entry.Price);
            return priced && !_file.Frozen ? OfferState.Buyable : OfferState.Unavailable;
        }

        public bool Begin(CatalogEntry entry, bool offerOn)
        {
            if (Offer(entry, offerOn) != OfferState.Buyable)
            {
                return false;
            }

            _busy = true;
            return true;
        }

        public PurchaseStep Apply(PurchaseResult result)
        {
            if (!Mine(result.Source, result.Sku))
            {
                return new PurchaseStep(PurchaseOutcome.Rejected);
            }

            _busy = false;
            string order = IsName(result.Order) ? result.Order : null;
            if (result.Status != PurchaseStatus.AwaitingPayment)
            {
                _awaitingUnnamed = false;
                if (order != null)
                {
                    _awaited.Remove(order);
                }
            }

            if (order != null && result.Status != PurchaseStatus.Paid)
            {
                _unwritten.Remove(order);
            }

            bool verified = order != null && result.Verification == Verification.Verified;
            switch (result.Status)
            {
                case PurchaseStatus.Cancelled:
                    return new PurchaseStep(PurchaseOutcome.Cancelled);
                case PurchaseStatus.Declined:
                    return new PurchaseStep(PurchaseOutcome.Declined);
                case PurchaseStatus.AwaitingPayment:
                    _awaitingUnnamed = order == null;
                    if (order != null && !_journal.TryGet(order, out _))
                    {
                        _awaited.Add(order);
                    }

                    return new PurchaseStep(PurchaseOutcome.AwaitingPayment);
                case PurchaseStatus.Paid:
                    return verified ? Pay(order, Context(result.Context)) : new PurchaseStep(PurchaseOutcome.Rejected);
                case PurchaseStatus.Confirmed:
                    return verified ? Restore(order, Context(result.Context)) : new PurchaseStep(PurchaseOutcome.Rejected);
                default:
                    return new PurchaseStep(PurchaseOutcome.Failed);
            }
        }

        public ConfirmOutcome Confirmed(string order, ConfirmStatus status)
        {
            if (!IsName(order) || !_journal.TryGet(order, out OrderState state) || state == OrderState.Revoked)
            {
                return ConfirmOutcome.Unknown;
            }

            if (status != ConfirmStatus.Confirmed && status != ConfirmStatus.AlreadyConfirmed)
            {
                return ConfirmOutcome.Retry;
            }

            if (state == OrderState.Granted)
            {
                Keep(_journal.Confirming(order));
            }

            return ConfirmOutcome.Confirmed;
        }

        public SnapshotOutcome Reconcile(PurchaseSnapshot snapshot)
        {
            if (!Mine(snapshot.Source, snapshot.Sku))
            {
                return SnapshotOutcome.Rejected;
            }

            string context = Context(snapshot.Context);
            bool owned = Owned;
            switch (snapshot.Ownership)
            {
                case Ownership.Owned:
                    if (context != null ? !_journal.Holds(context) : !owned)
                    {
                        Keep(_journal.Restoring(context));
                    }

                    return owned ? SnapshotOutcome.Kept : SnapshotOutcome.Restored;
                case Ownership.Revoked:
                    if (snapshot.Complete && context != null && _journal.Holds(context))
                    {
                        Keep(_journal.Revoking(context));
                    }

                    return owned && !Owned ? SnapshotOutcome.Revoked : SnapshotOutcome.Kept;
                default:
                    return SnapshotOutcome.Kept;
            }
        }

        private static string Context(string context)
        {
            return IsName(context) ? context : null;
        }

        private bool Mine(StoreSource source, string sku)
        {
            return source == Profile && string.Equals(sku, Sku, StringComparison.Ordinal);
        }

        private PurchaseStep Pay(string order, string context)
        {
            if (_journal.TryGet(order, out OrderState state))
            {
                return state == OrderState.Revoked ? new PurchaseStep(PurchaseOutcome.Rejected) : new PurchaseStep(PurchaseOutcome.AlreadyGranted, order);
            }

            PurchaseJournal next = _journal.WithOrder(order, OrderState.Granted, context);
            if (!_file.Write(next))
            {
                _unwritten.Add(order);
                return new PurchaseStep(PurchaseOutcome.NotWritten);
            }

            _journal = next;
            _unwritten.Remove(order);
            return new PurchaseStep(PurchaseOutcome.Granted, order);
        }

        private PurchaseStep Restore(string order, string context)
        {
            if (_journal.TryGet(order, out OrderState state))
            {
                if (state == OrderState.Revoked)
                {
                    return new PurchaseStep(PurchaseOutcome.Rejected);
                }

                if (state == OrderState.Granted)
                {
                    Keep(_journal.Confirming(order));
                }

                return new PurchaseStep(PurchaseOutcome.AlreadyGranted);
            }

            Keep(_journal.WithOrder(order, OrderState.Confirmed, context));
            return new PurchaseStep(PurchaseOutcome.Restored);
        }

        private void Keep(PurchaseJournal next)
        {
            _file.Write(next);
            _journal = next;
        }
    }
}
