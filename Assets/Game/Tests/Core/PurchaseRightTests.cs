using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public sealed class PurchaseRightTests
    {
        private const bool OfferOn = true;
        private const string PlayerSku = "candle_shop";
        private const string AccountA = "fixture-account-a";
        private const string AccountB = "fixture-account-b";

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public Exception Failure;
            public Exception ReadFailure;
            public string FailingKey;
            public int Writes;

            public string Read(string key)
            {
                if (ReadFailure != null)
                {
                    throw ReadFailure;
                }

                return Files.TryGetValue(key, out string text) ? text : null;
            }

            public void Write(string key, string text)
            {
                if (Failure != null)
                {
                    throw Failure;
                }

                if (key == FailingKey)
                {
                    throw FullDisk();
                }

                Writes++;
                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private static IOException FullDisk() => new IOException("There is not enough space on the disk for someone's purchase-right-fixture");

        private static PurchaseRight Right(Storage storage) => new PurchaseRight(storage, StoreSource.Fixture, LocalStore.Sku);

        private static string Journal(Storage storage) => storage.Read(PurchaseRight.FixtureKey);

        private static int Orders(Storage storage) => Journal(storage).Split('\n').Count(line => line.StartsWith("order=", StringComparison.Ordinal));

        private static PurchaseStep Deliver(PurchaseRight right, LocalStore store, PurchaseResult result)
        {
            PurchaseStep step = right.Apply(result);
            if (step.Confirm != null)
            {
                right.Confirmed(step.Confirm, store.Confirm(step.Confirm));
            }

            return step;
        }

        private static PurchaseResult Bought(PurchaseRight right, LocalStore store)
        {
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            Assert.AreEqual(PurchaseOutcome.Granted, Deliver(right, store, paid).Outcome);
            Assert.IsTrue(store.Acknowledged(paid.Order));
            return paid;
        }

        [Test]
        public void NoProduct_ShowsNoOffer_AndStartsNothing()
        {
            var store = new LocalStore { Catalog = CatalogStatus.NoProduct };
            var storage = new Storage();
            PurchaseRight right = Right(storage);

            Assert.AreEqual(OfferState.Hidden, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(storage.Files);
        }

        [Test]
        public void AStoreOutOfReach_ShowsNoPrice_AndStartsNothing()
        {
            var store = new LocalStore { Online = false };
            PurchaseRight right = Right(new Storage());

            Assert.AreEqual(OfferState.Unavailable, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));

            store.Online = true;
            store.Catalog = CatalogStatus.Unavailable;
            Assert.AreEqual(OfferState.Unavailable, right.Offer(store.Entry(), OfferOn));

            var noPrice = new CatalogEntry(StoreSource.Fixture, LocalStore.Sku, CatalogStatus.Available, " ");
            Assert.AreEqual(OfferState.Unavailable, right.Offer(noPrice, OfferOn));

            store.Catalog = CatalogStatus.Available;
            Assert.AreEqual(OfferState.Buyable, right.Offer(store.Entry(), OfferOn));
        }

        [Test]
        public void APress_GrantsNothing_AndASecondWaitsForTheFirst()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);

            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            Assert.IsFalse(right.Owned);
            Assert.AreEqual(OfferState.Busy, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));
            Assert.IsEmpty(storage.Files);
        }

        [TestCase(PurchaseStatus.Cancelled, PurchaseOutcome.Cancelled)]
        [TestCase(PurchaseStatus.Declined, PurchaseOutcome.Declined)]
        [TestCase(PurchaseStatus.Failed, PurchaseOutcome.Failed)]
        public void ACancelARefusalOrAnError_GivesNoRight(PurchaseStatus end, PurchaseOutcome outcome)
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));

            PurchaseStep step = right.Apply(store.Buy(end));
            Assert.AreEqual(outcome, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(storage.Files);
            Assert.AreEqual(OfferState.Buyable, right.Offer(store.Entry(), OfferOn), "the attempt is over, and the offer stands again");
        }

        [Test]
        public void AnAwaitedPayment_GivesNothingUntilItComesIn_ThenTheRight()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));

            PurchaseResult awaited = store.Buy(PurchaseStatus.AwaitingPayment);
            PurchaseStep step = right.Apply(awaited);
            Assert.AreEqual(PurchaseOutcome.AwaitingPayment, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.IsFalse(right.Owned);
            Assert.IsTrue(right.Awaiting);
            Assert.AreEqual(OfferState.Awaiting, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));

            PurchaseRight restarted = Right(storage);
            Assert.AreEqual(PurchaseOutcome.AwaitingPayment, restarted.Apply(store.Deliveries().Single()).Outcome);
            Assert.AreEqual(SnapshotOutcome.Kept, restarted.Reconcile(store.Snapshot()));
            Assert.IsFalse(restarted.Owned);
            Assert.IsEmpty(storage.Files);

            PurchaseStep paid = Deliver(restarted, store, store.Settle(awaited.Order, true));
            Assert.AreEqual(PurchaseOutcome.Granted, paid.Outcome);
            Assert.IsTrue(restarted.Owned);
            Assert.IsFalse(restarted.Awaiting);
            Assert.IsTrue(store.Acknowledged(awaited.Order));
            Assert.IsEmpty(restarted.Unconfirmed);
        }

        [Test]
        public void AnAwaitedPayment_CalledOff_GivesNoRight()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult awaited = store.Buy(PurchaseStatus.AwaitingPayment);
            right.Apply(awaited);

            PurchaseStep step = right.Apply(store.Settle(awaited.Order, false));
            Assert.AreEqual(PurchaseOutcome.Cancelled, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.IsFalse(right.Owned);
            Assert.IsFalse(right.Awaiting);
            Assert.AreEqual(OfferState.Buyable, right.Offer(store.Entry(), OfferOn));
            Assert.IsEmpty(store.Deliveries());
            Assert.IsEmpty(storage.Files);
        }

        [Test]
        public void AnAwaitedPaymentNotYetNamed_IsAwaited_TillAnythingElseComes()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));

            var unnamed = new PurchaseResult(StoreSource.Fixture, LocalStore.Sku, PurchaseStatus.AwaitingPayment);
            Assert.AreEqual(PurchaseOutcome.AwaitingPayment, right.Apply(unnamed).Outcome);
            Assert.IsTrue(right.Awaiting);
            Assert.AreEqual(OfferState.Awaiting, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));

            right.Apply(new PurchaseResult(StoreSource.Fixture, LocalStore.Sku, PurchaseStatus.Cancelled));
            Assert.IsFalse(right.Awaiting);
            Assert.AreEqual(OfferState.Buyable, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(storage.Files);
        }

        [Test]
        public void APaidOrder_IsWrittenWithTheRightAsOneRecord_BeforeItIsConfirmed()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));

            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            PurchaseStep step = right.Apply(paid);
            Assert.AreEqual(PurchaseOutcome.Granted, step.Outcome);
            Assert.AreEqual(paid.Order, step.Confirm);
            Assert.IsTrue(right.Owned);
            Assert.AreEqual(1, storage.Writes, "the right and its order in one write");
            StringAssert.Contains("order=" + paid.Order + ",granted," + AccountA + "\n", Journal(storage));
            Assert.IsTrue(Right(storage).Owned);
            Assert.IsFalse(store.Acknowledged(paid.Order));

            Assert.AreEqual(ConfirmOutcome.Confirmed, right.Confirmed(step.Confirm, store.Confirm(step.Confirm)));
            StringAssert.Contains("order=" + paid.Order + ",confirmed," + AccountA + "\n", Journal(storage));
            Assert.IsEmpty(right.Unconfirmed);
            Assert.AreEqual(OfferState.Owned, right.Offer(store.Entry(), OfferOn));
        }

        [Test]
        public void OneOrder_GivesOneRight_HoweverOftenItComes()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            Assert.AreEqual(PurchaseOutcome.Granted, right.Apply(paid).Outcome);
            string journal = Journal(storage);

            PurchaseStep again = right.Apply(paid);
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, again.Outcome);
            Assert.AreEqual(paid.Order, again.Confirm);
            Assert.AreEqual(journal, Journal(storage));
            Assert.AreEqual(ConfirmOutcome.Confirmed, right.Confirmed(again.Confirm, store.Confirm(again.Confirm)));

            PurchaseStep confirmed = right.Apply(store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, confirmed.Outcome);
            Assert.IsNull(confirmed.Confirm);

            PurchaseStep paidAgain = right.Apply(paid);
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, paidAgain.Outcome);
            Assert.AreEqual(ConfirmStatus.AlreadyConfirmed, store.Confirm(paidAgain.Confirm));
            Assert.AreEqual(ConfirmOutcome.Confirmed, right.Confirmed(paidAgain.Confirm, ConfirmStatus.AlreadyConfirmed));

            Assert.IsTrue(right.Owned);
            Assert.AreEqual(1, Orders(storage));
        }

        [Test]
        public void AFailedWrite_GivesNoRightAndNoConfirm_TillTheStoreDeliversTheOrderAgain()
        {
            var store = new LocalStore();
            var storage = new Storage { Failure = FullDisk() };
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));

            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            PurchaseStep step = right.Apply(paid);
            Assert.AreEqual(PurchaseOutcome.NotWritten, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(right.Unconfirmed);
            Assert.IsNotNull(right.WriteProblem);
            Assert.IsFalse(store.Acknowledged(paid.Order));

            Assert.AreEqual(OfferState.Delivering, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));

            storage.Failure = null;
            PurchaseStep again = Deliver(right, store, store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.Granted, again.Outcome);
            Assert.IsTrue(right.Owned);
            Assert.IsNull(right.WriteProblem);
            Assert.IsTrue(store.Acknowledged(paid.Order));
            Assert.AreEqual(1, Orders(storage));
        }

        [Test]
        public void AnErrorInAWrite_LeavesTheRightAsItWas()
        {
            var store = new LocalStore();
            var storage = new Storage { Failure = new InvalidOperationException("a bug in the storage") };
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);

            Assert.Throws<InvalidOperationException>(() => right.Apply(paid));
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(right.Unconfirmed);
            Assert.IsEmpty(storage.Files);

            storage.Failure = null;
            PurchaseStep step = Deliver(right, store, store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.Granted, step.Outcome);
            Assert.IsTrue(Right(storage).Owned);
            Assert.IsTrue(store.Acknowledged(paid.Order));
        }

        [Test]
        public void ARestartBetweenTheWriteAndTheConfirm_KeepsTheRight_AndConfirmsWhenTheOrderComesAgain()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            Assert.AreEqual(PurchaseOutcome.Granted, right.Apply(paid).Outcome);

            PurchaseRight restarted = Right(storage);
            Assert.IsTrue(restarted.Owned);
            Assert.IsNull(restarted.LoadProblem);
            CollectionAssert.AreEqual(new[] { paid.Order }, restarted.Unconfirmed);

            PurchaseStep step = Deliver(restarted, store, store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, step.Outcome);
            Assert.IsTrue(store.Acknowledged(paid.Order));
            Assert.IsEmpty(restarted.Unconfirmed);
            Assert.IsEmpty(Right(storage).Unconfirmed, "the confirm is written");
            Assert.AreEqual(1, Orders(storage));
        }

        [Test]
        public void AFailedConfirm_KeepsTheRight_AndIsMadeAgainWhenTheStoreDeliversTheOrder()
        {
            var store = new LocalStore { FailingConfirms = 1 };
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            PurchaseStep step = right.Apply(paid);

            Assert.AreEqual(ConfirmOutcome.Retry, right.Confirmed(step.Confirm, store.Confirm(step.Confirm)));
            Assert.IsTrue(right.Owned);
            CollectionAssert.AreEqual(new[] { paid.Order }, right.Unconfirmed);
            Assert.IsFalse(store.Acknowledged(paid.Order));

            PurchaseStep again = Deliver(right, store, store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, again.Outcome);
            Assert.IsTrue(store.Acknowledged(paid.Order));
            Assert.IsEmpty(right.Unconfirmed);
            Assert.AreEqual(2, store.Confirms);
        }

        [Test]
        public void AConfirmTheJournalLostToARestart_IsLearntWhenTheOrderComesConfirmed()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            PurchaseStep step = right.Apply(paid);

            storage.Failure = FullDisk();
            Assert.AreEqual(ConfirmOutcome.Confirmed, right.Confirmed(step.Confirm, store.Confirm(step.Confirm)));
            Assert.IsEmpty(right.Unconfirmed);
            storage.Failure = null;

            PurchaseRight restarted = Right(storage);
            CollectionAssert.AreEqual(new[] { paid.Order }, restarted.Unconfirmed);
            PurchaseStep confirmed = restarted.Apply(store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, confirmed.Outcome);
            Assert.IsNull(confirmed.Confirm);
            Assert.IsEmpty(Right(storage).Unconfirmed);
            Assert.AreEqual(1, store.Confirms);
        }

        [Test]
        public void AConfirmedOrder_LoadedAgainAfterARestart_ChangesNothing()
        {
            var store = new LocalStore();
            var storage = new Storage();
            Bought(Right(storage), store);
            string journal = Journal(storage);

            PurchaseRight restarted = Right(storage);
            PurchaseStep step = restarted.Apply(store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.AreEqual(SnapshotOutcome.Kept, restarted.Reconcile(store.Snapshot()));
            Assert.IsTrue(restarted.Owned);
            Assert.AreEqual(journal, Journal(storage));
            Assert.AreEqual(1, store.Confirms);
        }

        [Test]
        public void AnEmptyProfile_IsRestoredFromTheStore_AsNoNewPurchase()
        {
            var store = new LocalStore();
            Bought(Right(new Storage()), store);

            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsFalse(right.Owned);
            Assert.AreEqual(SnapshotOutcome.Restored, right.Reconcile(store.Snapshot()));
            Assert.IsTrue(right.Owned);
            StringAssert.Contains("restored=" + AccountA + "\n", Journal(storage));
            Assert.AreEqual(0, Orders(storage), "a restore is no order of its own");
            Assert.IsTrue(Right(storage).Owned);

            PurchaseRight viaOrder = Right(new Storage());
            PurchaseStep step = viaOrder.Apply(store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.Restored, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.IsTrue(viaOrder.Owned);

            Assert.AreEqual(1, store.Confirms, "a restore confirms nothing");
        }

        [Test]
        public void ARevokeTheStoreVouchesFor_TakesTheRightBack()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            PurchaseResult paid = Bought(right, store);

            store.Refund(paid.Order);
            Assert.AreEqual(SnapshotOutcome.Revoked, right.Reconcile(store.Snapshot()));
            Assert.IsFalse(right.Owned);
            Assert.IsFalse(Right(storage).Owned, "the revoke is written");
            StringAssert.Contains("order=" + paid.Order + ",revoked," + AccountA + "\n", Journal(storage));

            Assert.AreEqual(PurchaseOutcome.Rejected, right.Apply(paid).Outcome);
            Assert.AreEqual(ConfirmOutcome.Unknown, right.Confirmed(paid.Order, ConfirmStatus.Confirmed));
            Assert.IsFalse(right.Owned);

            Assert.AreEqual(OfferState.Buyable, right.Offer(store.Entry(), OfferOn));
            Bought(right, store);
            Assert.IsTrue(right.Owned);
        }

        [Test]
        public void Offline_TheRightComesFromTheJournal_AndStays()
        {
            var store = new LocalStore();
            var storage = new Storage();
            Bought(Right(storage), store);

            store.Online = false;
            PurchaseRight restarted = Right(storage);
            Assert.IsTrue(restarted.Owned);
            Assert.IsEmpty(store.Deliveries());
            Assert.AreEqual(SnapshotOutcome.Kept, restarted.Reconcile(store.Snapshot()));
            Assert.IsTrue(restarted.Owned);
            Assert.AreEqual(OfferState.Owned, restarted.Offer(store.Entry(), OfferOn));
        }

        [Test]
        public void APartialOrUnsureFetch_KeepsTheRight_EvenIfItSaysRevoked()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            PurchaseResult paid = Bought(right, store);
            store.Refund(paid.Order);

            store.Partial = true;
            Assert.AreEqual(Ownership.Revoked, store.Snapshot().Ownership);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(store.Snapshot()));
            Assert.IsTrue(right.Owned);

            var unsure = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Unknown, true, store.Context);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(unsure));
            Assert.IsTrue(right.Owned);
            Assert.IsTrue(Right(storage).Owned);

            store.Partial = false;
            Assert.AreEqual(SnapshotOutcome.Revoked, right.Reconcile(store.Snapshot()));
            Assert.IsFalse(right.Owned);
        }

        [Test]
        public void ARevokeOfAnotherContext_OrOfNone_KeepsTheRight()
        {
            var store = new LocalStore();
            PurchaseRight right = Right(new Storage());
            Bought(right, store);

            var otherAccount = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Revoked, true, AccountB);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(otherAccount));
            var noContext = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Revoked, true, null);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(noContext));
            Assert.IsTrue(right.Owned);

            store.Context = AccountB;
            Assert.IsEmpty(store.Deliveries());
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(store.Snapshot()));
            Assert.IsTrue(right.Owned);
        }

        [Test]
        public void ARevokeInOneAccount_LeavesAnotherAccountsOrder()
        {
            var store = new LocalStore { FailingConfirms = 1 };
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseResult paidA = store.Buy(PurchaseStatus.Paid);
            PurchaseStep step = right.Apply(paidA);
            Assert.AreEqual(ConfirmOutcome.Retry, right.Confirmed(step.Confirm, store.Confirm(step.Confirm)));

            store.Context = AccountB;
            PurchaseResult paidB = store.Buy(PurchaseStatus.Paid);
            Assert.AreEqual(ConfirmStatus.Confirmed, store.Confirm(paidB.Order));
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(store.Snapshot()), "B owns it too; the right already stood");
            store.Refund(paidB.Order);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(store.Snapshot()), "B's revoke leaves A's order");
            Assert.IsTrue(right.Owned);
            CollectionAssert.AreEqual(new[] { paidA.Order }, right.Unconfirmed);

            store.Context = AccountA;
            PurchaseStep again = Deliver(right, store, store.Deliveries().Single());
            Assert.AreEqual(PurchaseOutcome.AlreadyGranted, again.Outcome);
            Assert.IsTrue(store.Acknowledged(paidA.Order));
            Assert.IsEmpty(right.Unconfirmed);
            Assert.IsTrue(Right(storage).Owned);

            store.Refund(paidA.Order);
            Assert.AreEqual(SnapshotOutcome.Revoked, right.Reconcile(store.Snapshot()));
            Assert.IsFalse(right.Owned);
        }

        [Test]
        public void AnOrderWithNoContext_IsTakenBackByNoFetch()
        {
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            var paid = new PurchaseResult(StoreSource.Fixture, LocalStore.Sku, PurchaseStatus.Paid, "fixture-order-7", Verification.Verified, null);
            Assert.AreEqual(PurchaseOutcome.Granted, right.Apply(paid).Outcome);

            foreach (string context in new[] { AccountA, null })
            {
                var revoked = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Revoked, true, context);
                Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(revoked));
            }

            Assert.IsTrue(right.Owned);
            Assert.IsTrue(Right(storage).Owned);
        }

        [Test]
        public void AnOwnedFetchThatNamesNoContext_DoesNotOutlastARefund()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            PurchaseResult paid = Bought(right, store);
            string journal = Journal(storage);

            var unnamed = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Owned, true, null);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(unnamed));
            Assert.AreEqual(journal, Journal(storage), "nothing is marked while a named context holds the right");

            store.Refund(paid.Order);
            Assert.AreEqual(SnapshotOutcome.Revoked, right.Reconcile(store.Snapshot()));
            Assert.IsFalse(right.Owned);

            PurchaseRight empty = Right(new Storage());
            Assert.AreEqual(SnapshotOutcome.Restored, empty.Reconcile(unnamed));
            Assert.IsTrue(empty.Owned);
        }

        [Test]
        public void AnUnknownUnverifiedOrUnmarkedResult_GivesNoRight()
        {
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            const string sku = LocalStore.Sku;
            const string order = "fixture-order-9";
            PurchaseResult[] results =
            {
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Failed, order, Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, order, Verification.Unknown, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, order, Verification.Failed, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, null, Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, "a token\nover two lines", Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, "an,order", Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Paid, new string('a', PurchaseRight.MaxName + 1), Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, PurchaseStatus.Confirmed, order, Verification.Unknown, AccountA),
                new PurchaseResult(StoreSource.Fixture, sku, (PurchaseStatus)99, order, Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Fixture, "fixture.other", PurchaseStatus.Paid, order, Verification.Verified, AccountA),
                new PurchaseResult(StoreSource.Unmarked, sku, PurchaseStatus.Paid, order, Verification.Verified, AccountA),
                default(PurchaseResult),
            };

            foreach (PurchaseResult result in results)
            {
                PurchaseStep step = right.Apply(result);
                Assert.That(step.Outcome, Is.EqualTo(PurchaseOutcome.Rejected).Or.EqualTo(PurchaseOutcome.Failed), result.Status.ToString());
                Assert.IsNull(step.Confirm);
            }

            Assert.AreEqual(SnapshotOutcome.Rejected, right.Reconcile(default(PurchaseSnapshot)));
            Assert.AreEqual(OfferState.Hidden, right.Offer(default(CatalogEntry), OfferOn));
            Assert.AreEqual(ConfirmOutcome.Unknown, right.Confirmed(order, ConfirmStatus.Confirmed));
            Assert.IsFalse(right.Owned);
            Assert.IsEmpty(storage.Files);
        }

        [Test]
        public void TheFixturesWord_NeverReachesAPlayersRight()
        {
            var storage = new Storage();
            var player = new PurchaseRight(storage, StoreSource.Store, PlayerSku);

            var paid = new PurchaseResult(StoreSource.Fixture, PlayerSku, PurchaseStatus.Paid, "fixture-order-1", Verification.Verified, AccountA);
            Assert.AreEqual(PurchaseOutcome.Rejected, player.Apply(paid).Outcome);
            Assert.AreEqual(SnapshotOutcome.Rejected, player.Reconcile(new PurchaseSnapshot(StoreSource.Fixture, PlayerSku, Ownership.Owned, true, AccountA)));
            Assert.AreEqual(OfferState.Hidden, player.Offer(new CatalogEntry(StoreSource.Fixture, PlayerSku, CatalogStatus.Available, LocalStore.Price), OfferOn));
            Assert.IsFalse(player.Owned);
            Assert.IsEmpty(storage.Files);

            var store = new LocalStore();
            PurchaseRight fixture = Right(storage);
            Bought(fixture, store);
            CollectionAssert.AreEquivalent(new[] { PurchaseRight.FixtureKey }, storage.Files.Keys);
            Assert.IsFalse(new PurchaseRight(storage, StoreSource.Store, PlayerSku).Owned);

            var stores = new PurchaseResult(StoreSource.Store, LocalStore.Sku, PurchaseStatus.Paid, "order-1", Verification.Verified, AccountA);
            Assert.AreEqual(PurchaseOutcome.Rejected, Right(new Storage()).Apply(stores).Outcome);

            Assert.Throws<ArgumentException>(() => new PurchaseRight(storage, StoreSource.Store, LocalStore.Sku));
            Assert.Throws<ArgumentException>(() => new PurchaseRight(storage, StoreSource.Fixture, PlayerSku));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PurchaseRight(storage, StoreSource.Unmarked, PlayerSku));
        }

        [Test]
        public void TheOfferSwitchedOff_HidesTheOffer_ButNotADeliveryOrARestore()
        {
            var store = new LocalStore();
            PurchaseRight right = Right(new Storage());
            Assert.AreEqual(OfferState.Hidden, right.Offer(store.Entry(), false));
            Assert.IsFalse(right.Begin(store.Entry(), false));

            PurchaseResult paid = store.Buy(PurchaseStatus.Paid);
            Assert.AreEqual(PurchaseOutcome.Granted, Deliver(right, store, paid).Outcome);
            Assert.IsTrue(store.Acknowledged(paid.Order));
            Assert.AreEqual(OfferState.Owned, right.Offer(store.Entry(), false));

            PurchaseRight empty = Right(new Storage());
            Assert.AreEqual(SnapshotOutcome.Restored, empty.Reconcile(store.Snapshot()));
            Assert.IsTrue(empty.Owned);
        }

        [Test]
        public void TheJournal_IsASaveOfItsOwn_ApartFromTheGamesProgress()
        {
            const string progress = "v9\nthe game's progress";
            var storage = new Storage();
            storage.Files[GameModel.SaveKey] = progress;
            storage.Files[PrivacyService.Key] = "allow";

            Bought(Right(storage), new LocalStore());
            Assert.AreEqual(progress, storage.Files[GameModel.SaveKey]);
            Assert.AreEqual("allow", storage.Files[PrivacyService.Key]);
            CollectionAssert.AreEquivalent(new[] { GameModel.SaveKey, PrivacyService.Key, PurchaseRight.FixtureKey }, storage.Files.Keys);
            CollectionAssert.DoesNotContain(new[] { GameModel.SaveKey, PrivacyService.Key, PurchaseRight.FixtureKey }, PurchaseRight.StoreKey);
        }

        [Test]
        public void TheLog_HoldsStatusesOnly()
        {
            var store = new LocalStore();
            var storage = new Storage();
            PurchaseRight right = Right(storage);
            Assert.IsTrue(right.Begin(store.Entry(), OfferOn));
            PurchaseStep granted = right.Apply(store.Buy(PurchaseStatus.Paid));
            Assert.AreEqual("purchase: Granted, confirm asked", granted.ToString());
            Assert.AreEqual("right: owned, 1 to confirm", right.ToString());

            storage.Failure = FullDisk();
            PurchaseStep notWritten = right.Apply(store.Buy(PurchaseStatus.Paid));
            Assert.AreEqual("purchase: NotWritten", notWritten.ToString());
            Assert.AreEqual("right: owned, 1 to confirm, a paid order not written", right.ToString());

            foreach (string line in new[] { granted.ToString(), notWritten.ToString(), right.ToString(), right.WriteProblem })
            {
                StringAssert.DoesNotContain("fixture-order", line);
                StringAssert.DoesNotContain(store.Context, line);
                StringAssert.DoesNotContain("someone", line);
            }
        }

        [Test]
        public void ADamagedJournal_IsKeptAside_AndTheStoreBringsTheRightBack()
        {
            var store = new LocalStore();
            Bought(Right(new Storage()), store);

            string[] damaged =
            {
                "not a journal",
                "v1\nprofile=store\nsku=candle_shop\n",
                "v1\nprofile=fixture\nsku=fixture.candle_shop\norder=x,granted,\norder=x,confirmed,\n",
                "v1\nprofile=fixture\nsku=fixture.candle_shop\norder=x,given,\n",
            };
            foreach (string text in damaged)
            {
                var storage = new Storage();
                storage.Files[PurchaseRight.FixtureKey] = text;
                PurchaseRight right = Right(storage);
                Assert.IsFalse(right.Owned, text);
                Assert.IsNotNull(right.LoadProblem, text);

                Assert.AreEqual(SnapshotOutcome.Restored, right.Reconcile(store.Snapshot()));
                Assert.AreEqual(text, storage.Files[PurchaseRight.FixtureKey + PurchaseRight.DamagedSuffix]);
                Assert.IsTrue(Right(storage).Owned);
                Assert.IsNull(Right(storage).LoadProblem);
            }
        }

        [Test]
        public void ADamagedJournal_IsNotReplaced_TillItsCopyIsMade()
        {
            var store = new LocalStore();
            Bought(Right(new Storage()), store);
            var storage = new Storage { FailingKey = PurchaseRight.FixtureKey + PurchaseRight.DamagedSuffix };
            storage.Files[PurchaseRight.FixtureKey] = "not a journal";
            PurchaseRight right = Right(storage);

            Assert.AreEqual(SnapshotOutcome.Restored, right.Reconcile(store.Snapshot()));
            Assert.IsTrue(right.Owned);
            Assert.IsNotNull(right.WriteProblem);
            Assert.AreEqual("not a journal", storage.Files[PurchaseRight.FixtureKey]);

            storage.FailingKey = null;
            var owned = new PurchaseSnapshot(StoreSource.Fixture, LocalStore.Sku, Ownership.Owned, true, AccountB);
            Assert.AreEqual(SnapshotOutcome.Kept, right.Reconcile(owned));
            Assert.IsNull(right.WriteProblem);
            Assert.AreEqual("not a journal", storage.Files[PurchaseRight.FixtureKey + PurchaseRight.DamagedSuffix]);
            Assert.IsTrue(Right(storage).Owned);
        }

        [Test]
        public void AJournalThatCannotBeRead_IsLeftAsItIs_AndNothingIsSold()
        {
            var storage = new Storage { ReadFailure = new UnauthorizedAccessException("access to the journal is denied") };
            PurchaseRight right = Right(storage);
            Assert.IsNotNull(right.LoadProblem);
            Assert.IsFalse(right.Owned);

            var store = new LocalStore();
            Assert.AreEqual(OfferState.Unavailable, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));
            PurchaseStep step = right.Apply(store.Buy(PurchaseStatus.Paid));
            Assert.AreEqual(PurchaseOutcome.NotWritten, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.AreEqual(0, storage.Writes);
        }

        [Test]
        public void AJournalOfAnotherVersion_IsLeftAsItIs_AndNothingIsSold()
        {
            const string newer = "v2\nprofile=fixture\nsomething newer";
            var storage = new Storage();
            storage.Files[PurchaseRight.FixtureKey] = newer;
            PurchaseRight right = Right(storage);
            Assert.IsNotNull(right.LoadProblem);

            var store = new LocalStore();
            Assert.AreEqual(OfferState.Unavailable, right.Offer(store.Entry(), OfferOn));
            Assert.IsFalse(right.Begin(store.Entry(), OfferOn));

            PurchaseStep step = right.Apply(store.Buy(PurchaseStatus.Paid));
            Assert.AreEqual(PurchaseOutcome.NotWritten, step.Outcome);
            Assert.IsNull(step.Confirm);
            Assert.AreEqual(OfferState.Delivering, right.Offer(store.Entry(), OfferOn));

            Assert.AreEqual(SnapshotOutcome.Restored, right.Reconcile(store.Snapshot()));
            Assert.IsTrue(right.Owned);
            Assert.AreEqual(newer, storage.Files[PurchaseRight.FixtureKey]);
            CollectionAssert.AreEquivalent(new[] { PurchaseRight.FixtureKey }, storage.Files.Keys);
        }
    }
}
