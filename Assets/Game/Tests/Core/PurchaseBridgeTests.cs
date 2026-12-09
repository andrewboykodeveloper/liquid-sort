using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public sealed class PurchaseBridgeTests
    {
        private const string Sku = LocalStore.Sku;
        private const string OrderA = "gp-test-order-a";
        private const string OrderB = "gp-test-order-b";
        private static readonly PurchaseTiming s_timing = new PurchaseTiming(10, 80, 30);

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool Failing;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (Failing)
                {
                    throw new IOException("There is not enough space on the disk");
                }

                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private sealed class CheckingStore : IStore
        {
            private readonly Storage _storage;

            public CheckingStore(Storage storage)
            {
                _storage = storage;
            }

            public FakeStore Fake { get; } = new FakeStore();

            public List<bool> WrittenAtConfirm { get; } = new List<bool>();

            public void Start(IReadOnlyList<string> skus) => Fake.Start(skus);

            public void Refresh() => Fake.Refresh();

            public void Buy(string sku, string profileTag = null) => Fake.Buy(sku, profileTag);

            public void Confirm(string orderRef)
            {
                string journal = _storage.Read(PurchaseRight.FixtureKey) ?? string.Empty;
                WrittenAtConfirm.Add(journal.Contains("order=" + orderRef + ","));
                Fake.Confirm(orderRef);
            }

            public IReadOnlyList<StoreEvent> TakeEvents() => Fake.TakeEvents();
        }

        private sealed class Rig
        {
            public Rig(Storage storage)
            {
                Storage = storage;
                Store = new CheckingStore(storage);
                Bridge = new PurchaseBridge(Store, new PurchaseRight(storage, StoreSource.Fixture, Sku), s_timing);
                Bridge.Delivered += () => Delivered++;
                Bridge.Start();
            }

            public Storage Storage { get; }

            public CheckingStore Store { get; }

            public FakeStore Fake => Store.Fake;

            public PurchaseBridge Bridge { get; }

            public PurchaseRight Right => Bridge.Right;

            public int Delivered { get; private set; }

            public double Now { get; private set; }

            public string Journal => Storage.Read(PurchaseRight.FixtureKey) ?? string.Empty;

            public void Answer(params StoreEvent[] events)
            {
                foreach (StoreEvent e in events)
                {
                    Fake.Push(e);
                }

                Bridge.Tick(0);
            }

            public void At(double seconds)
            {
                Bridge.Tick(seconds - Now);
                Now = seconds;
            }

            public List<double> FetchesUpTo(double last, Func<StoreEvent[]> afterFetch = null)
            {
                var fetches = new List<double>();
                int before = Fake.Refreshes;
                for (double t = Now + 1; t <= last; t++)
                {
                    At(t);
                    if (Fake.Refreshes > before + fetches.Count)
                    {
                        fetches.Add(t);
                        if (afterFetch != null)
                        {
                            Answer(afterFetch());
                        }
                    }
                }

                return fetches;
            }
        }

        private static StoreEvent Products(bool available = true) =>
            StoreEvent.ProductsOf(new[] { new StoreProduct(Sku, LocalStore.Price, "USD", 0.99m, available) }, Array.Empty<string>());

        private static StoreEvent Paid(string order, OrderCheck check = OrderCheck.Verified, bool redelivered = false) =>
            StoreEvent.Paid(new StoreOrder(order, Sku, check, check == OrderCheck.Verified ? null : "not checked", null, redelivered));

        private static StoreEvent Listed(SkuState state, string order, OrderCheck check = OrderCheck.Verified) =>
            StoreEvent.PurchasesOf(new StoreSnapshot(new[] { new SnapshotItem(Sku, state, order, check) }));

        private static StoreEvent NothingListed() => StoreEvent.PurchasesOf(new StoreSnapshot(Array.Empty<SnapshotItem>()));

        private static Rig Selling(Storage storage = null)
        {
            var rig = new Rig(storage ?? new Storage());
            rig.Answer(StoreEvent.Connected(), Products());
            rig.Bridge.OfferOn = true;
            return rig;
        }

        private static Rig Bought(Storage storage = null)
        {
            Rig rig = Selling(storage);
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));
            rig.Answer(StoreEvent.Confirmed(OrderA));
            Assert.IsTrue(rig.Right.Owned);
            return rig;
        }

        [Test]
        public void TheStart_AsksForThisProductOnly_AndOffersNothingWhileTheSwitchIsOff()
        {
            var rig = new Rig(new Storage());
            rig.Bridge.Start();
            Assert.AreEqual(1, rig.Fake.Starts);
            CollectionAssert.AreEqual(new[] { Sku }, rig.Fake.Skus);

            rig.Answer(StoreEvent.Connected(), Products());
            Assert.IsFalse(rig.Bridge.OfferOn, "the new-offer switch is off by default");
            Assert.AreEqual(OfferState.Hidden, rig.Bridge.Offer);
            Assert.IsFalse(rig.Bridge.Buy());
            Assert.IsEmpty(rig.Fake.Buys);

            rig.Bridge.OfferOn = true;
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);
            Assert.AreEqual(LocalStore.Price, rig.Bridge.Catalog.Price);
        }

        [Test]
        public void ThePriceAndTheOffer_ComeOnlyFromTheStore()
        {
            var rig = new Rig(new Storage()) { Bridge = { OfferOn = true } };
            Assert.AreEqual(OfferState.Unavailable, rig.Bridge.Offer, "nothing said yet");

            rig.Answer(Products(available: false));
            Assert.AreEqual(OfferState.Unavailable, rig.Bridge.Offer);

            rig.Answer(StoreEvent.ProductsOf(Array.Empty<StoreProduct>(), new[] { Sku }));
            Assert.AreEqual(OfferState.Hidden, rig.Bridge.Offer, "the store has no such product");

            rig.Answer(StoreEvent.ProductsFailed(new[] { Sku }, "no answer"));
            Assert.AreEqual(OfferState.Unavailable, rig.Bridge.Offer);

            rig.Answer(Products());
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);
        }

        [Test]
        public void FailingProductsWhileListsCome_AskForNoFetchOfTheirOwn()
        {
            var rig = new Rig(new Storage()) { Bridge = { OfferOn = true } };
            rig.Answer(StoreEvent.Connected(), StoreEvent.ProductsFailed(new[] { Sku }, "unknown, or an error"), NothingListed());
            Assert.AreEqual(OfferState.Unavailable, rig.Bridge.Offer);
            Assert.AreEqual(double.PositiveInfinity, rig.Bridge.FetchDue, "out of reach till the next fetch");
            CollectionAssert.IsEmpty(rig.FetchesUpTo(1000));

            rig.Bridge.Resume();
            rig.At(1001);
            Assert.AreEqual(1, rig.Fake.Refreshes, "the next fetch, a resume's, asks for the product again");
        }

        [Test]
        public void APaidOrder_IsWrittenBeforeItIsConfirmed_AndConfirmedOnce()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            Assert.AreEqual((Sku, (string)null), rig.Fake.Buys.Single());
            Assert.AreEqual(OfferState.Busy, rig.Bridge.Offer);
            Assert.IsFalse(rig.Right.Owned, "a press grants nothing");

            rig.Answer(Paid(OrderA));
            Assert.IsTrue(rig.Right.Owned);
            CollectionAssert.AreEqual(new[] { OrderA }, rig.Fake.Confirms);
            CollectionAssert.AreEqual(new[] { true }, rig.Store.WrittenAtConfirm, "the right and the order were written before the confirm");
            Assert.AreEqual(1, rig.Delivered);

            rig.Answer(StoreEvent.Confirmed(OrderA));
            StringAssert.Contains("order=" + OrderA + ",confirmed,", rig.Journal);
            Assert.IsEmpty(rig.Right.Unconfirmed);
            Assert.AreEqual(OfferState.Owned, rig.Bridge.Offer);
            CollectionAssert.IsEmpty(rig.FetchesUpTo(1000), "nothing waits, so nothing is asked");
            Assert.AreEqual(1, rig.Fake.Confirms.Count);
        }

        [Test]
        public void AnAwaitedPayment_GrantsNothing_TillItIsPaid()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());

            rig.Answer(StoreEvent.AwaitingPayment(Sku));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer, "awaited before the store names the order");
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(10, rig.Bridge.FetchDue, "a fetch, to learn which order waits");

            rig.At(10);
            Assert.AreEqual(1, rig.Fake.Refreshes);
            rig.Answer(Listed(SkuState.AwaitingPayment, OrderA));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer);
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);

            rig.Answer(Paid(OrderA, redelivered: true));
            Assert.IsTrue(rig.Right.Owned);
            CollectionAssert.AreEqual(new[] { OrderA }, rig.Fake.Confirms);
            CollectionAssert.AreEqual(new[] { true }, rig.Store.WrittenAtConfirm);
            Assert.AreEqual(1, rig.Delivered);
        }

        [Test]
        public void AnAwaitedPayment_TheListNoLongerHolds_IsNoLongerAwaited()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(StoreEvent.AwaitingPayment(Sku), Listed(SkuState.AwaitingPayment, OrderA));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer);

            rig.Answer(NothingListed());
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);

            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(StoreEvent.AwaitingPayment(Sku));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer);
            rig.Answer(NothingListed());
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);

            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);
        }

        [Test]
        public void AnAwaitedPaymentReplacedOrUnnamedInTheList_LeavesNothingStuck()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(StoreEvent.AwaitingPayment(Sku), Listed(SkuState.AwaitingPayment, OrderA));

            rig.Answer(Listed(SkuState.AwaitingPayment, OrderB));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer);
            rig.Answer(NothingListed());
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);

            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Listed(SkuState.AwaitingPayment, OrderA), Listed(SkuState.AwaitingPayment, null, OrderCheck.None));
            Assert.AreEqual(OfferState.Awaiting, rig.Bridge.Offer);
            rig.Answer(NothingListed());
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
        }

        [Test]
        public void AFailedWrite_ConfirmsNothing_AndFetchesTheOrderAgainByItself()
        {
            var storage = new Storage();
            Rig rig = Selling(storage);
            Assert.IsTrue(rig.Bridge.Buy());

            storage.Failing = true;
            rig.Answer(Paid(OrderA));
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms, "no confirm without a record");
            Assert.AreEqual(OfferState.Delivering, rig.Bridge.Offer);
            Assert.AreEqual(0, rig.Delivered);
            Assert.AreEqual(10, rig.Bridge.FetchDue, "fetched again with no resume");

            storage.Failing = false;
            rig.At(10);
            Assert.AreEqual(1, rig.Fake.Refreshes);
            rig.Answer(Listed(SkuState.Unconfirmed, OrderA));
            Assert.IsTrue(rig.Right.Owned);
            CollectionAssert.AreEqual(new[] { OrderA }, rig.Fake.Confirms);
            CollectionAssert.AreEqual(new[] { true }, rig.Store.WrittenAtConfirm);
            Assert.AreEqual(1, rig.Delivered);
        }

        [Test]
        public void ARestartBeforeTheConfirm_ConfirmsAtTheNextStart_WithNoSecondGrant()
        {
            var storage = new Storage();
            Rig rig = Selling(storage);
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));
            Assert.AreEqual(1, rig.Delivered);

            var next = new Rig(storage);
            Assert.IsTrue(next.Right.Owned);
            CollectionAssert.AreEqual(new[] { OrderA }, next.Right.Unconfirmed);

            next.Answer(StoreEvent.Connected(), Paid(OrderA, redelivered: true));
            CollectionAssert.AreEqual(new[] { OrderA }, next.Fake.Confirms);
            Assert.AreEqual(0, next.Delivered, "no second grant");

            next.Answer(StoreEvent.Confirmed(OrderA));
            Assert.IsEmpty(next.Right.Unconfirmed);
            Assert.AreEqual(1, next.Journal.Split('\n').Count(line => line.StartsWith("order=", StringComparison.Ordinal)));
        }

        [Test]
        public void AFailedConfirm_IsMadeAgainAfterAFetch_WithPausesThatGrow()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));
            var pauses = new List<double>();
            double last = 0;
            for (int i = 0; i < 5; i++)
            {
                rig.Answer(StoreEvent.ConfirmFailed(OrderA, "the store did not take it", retryable: true));
                Assert.IsTrue(rig.Right.Owned, "the right stays");
                Assert.AreEqual(i + 1, rig.Fake.Confirms.Count, "no confirm again before a fetch");
                pauses.Add(rig.Bridge.FetchDue - last);
                last = rig.Bridge.FetchDue;
                rig.At(last);
                Assert.AreEqual(i + 1, rig.Fake.Refreshes);
                rig.Answer(Listed(SkuState.Unconfirmed, OrderA));
                Assert.AreEqual(i + 2, rig.Fake.Confirms.Count, "confirmed again once the store lists it");
            }

            CollectionAssert.AreEqual(new double[] { 10, 20, 40, 80, 80 }, pauses);
            Assert.AreEqual(1, rig.Delivered, "never granted again");

            rig.Answer(StoreEvent.Confirmed(OrderA));
            Assert.IsEmpty(rig.Right.Unconfirmed);
            rig.Bridge.Resume();
            Assert.AreEqual(last + 10, rig.Bridge.FetchDue, "a confirm that went through brings the first pause back");
        }

        [Test]
        public void ALostConfirmAnswer_IsFetchedAgainAfterTheWait()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));

            rig.At(29);
            Assert.AreEqual(0, rig.Fake.Refreshes);
            rig.At(30);
            Assert.AreEqual(1, rig.Fake.Refreshes, "the answer is taken as lost, and the order fetched again");
            rig.Answer(Listed(SkuState.Unconfirmed, OrderA));
            Assert.AreEqual(2, rig.Fake.Confirms.Count);

            rig.At(59);
            Assert.AreEqual(1, rig.Fake.Refreshes);
            rig.At(60);
            Assert.AreEqual(2, rig.Fake.Refreshes);

            rig.Answer(Listed(SkuState.Owned, OrderA));
            CollectionAssert.IsEmpty(rig.FetchesUpTo(1000));
            Assert.IsEmpty(rig.Right.Unconfirmed);
            Assert.AreEqual(1, rig.Delivered);
        }

        [Test]
        public void AnUnansweredFetch_WhileAnOrderWaits_IsAskedAgain_WithPausesThatGrow()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));
            rig.Answer(StoreEvent.ConfirmFailed(OrderA, "the store did not take it", retryable: true));

            CollectionAssert.AreEqual(new double[] { 10, 40, 80, 160, 240, 320, 400 }, rig.FetchesUpTo(400));
            Assert.AreEqual(1, rig.Fake.Confirms.Count);
            Assert.IsTrue(rig.Right.Owned);
        }

        [Test]
        public void AConnectionThatDropsAgainAndAgain_IsAskedAgain_WithPausesThatGrow()
        {
            var rig = new Rig(new Storage());
            StoreEvent[] Drop() => new[] { StoreEvent.Connected(), StoreEvent.Unavailable("the connection was lost", retryable: true) };
            rig.Answer(Drop());
            CollectionAssert.AreEqual(new double[] { 10, 30, 70, 150, 230, 310, 390 }, rig.FetchesUpTo(400, Drop));
        }

        [Test]
        public void AnOrderTheListNoLongerHoldsUnconfirmed_IsNoLongerWaitedFor()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));
            rig.Answer(StoreEvent.ConfirmFailed(OrderA, "the store did not take it", retryable: true));
            rig.At(10);
            Assert.AreEqual(1, rig.Fake.Refreshes);

            rig.Answer(NothingListed());
            CollectionAssert.IsEmpty(rig.FetchesUpTo(1000), "nothing more is asked for it");
            Assert.IsTrue(rig.Right.Owned, "the right stays: the client cannot see a refund");

            rig.Bridge.Resume();
            rig.At(1000);
            Assert.AreEqual(2, rig.Fake.Refreshes);
            rig.Answer(Paid(OrderB));
            rig.Answer(StoreEvent.ConfirmFailed(OrderB, "the store did not take it", retryable: true));
            Assert.AreEqual(1010, rig.Bridge.FetchDue);
        }

        [Test]
        public void AConfirmAlreadyMade_AndRepeatedSignals_ChangeNothing()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA));

            rig.Answer(Paid(OrderA, redelivered: true));
            Assert.AreEqual(1, rig.Fake.Confirms.Count);
            rig.At(30);
            rig.Answer(Paid(OrderA, redelivered: true));
            Assert.AreEqual(2, rig.Fake.Confirms.Count);

            rig.Answer(StoreEvent.AlreadyConfirmed(OrderA));
            string journal = rig.Journal;
            StringAssert.Contains("order=" + OrderA + ",confirmed,", journal);
            rig.Answer(StoreEvent.Confirmed(OrderA), StoreEvent.AlreadyConfirmed(OrderA));
            rig.Answer(Listed(SkuState.Owned, OrderA));
            Assert.AreEqual(journal, rig.Journal);
            Assert.AreEqual(1, rig.Delivered);
            Assert.AreEqual(2, rig.Fake.Confirms.Count);
        }

        [Test]
        public void ARestoreIntoAnEmptyProfile_ConfirmsNothing_AndIsNoNewPurchase()
        {
            var rig = new Rig(new Storage());
            Assert.IsFalse(rig.Bridge.OfferOn);
            rig.Answer(StoreEvent.Connected(), Listed(SkuState.Owned, OrderA));
            Assert.IsTrue(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);
            Assert.AreEqual(OfferState.Owned, rig.Bridge.Offer);
        }

        [Test]
        public void AnUnconfirmedOrderFoundAtTheStart_IsGrantedAndConfirmed_WithTheSwitchOff()
        {
            var rig = new Rig(new Storage());
            rig.Answer(StoreEvent.Connected(), Listed(SkuState.Unconfirmed, OrderA));
            Assert.IsTrue(rig.Right.Owned);
            CollectionAssert.AreEqual(new[] { OrderA }, rig.Fake.Confirms);
            CollectionAssert.AreEqual(new[] { true }, rig.Store.WrittenAtConfirm);
            Assert.AreEqual(1, rig.Delivered);
        }

        [TestCase(OrderCheck.NoKey)]
        [TestCase(OrderCheck.Failed)]
        [TestCase(OrderCheck.None)]
        public void AnUncheckedOrder_GrantsNothing_AndConfirmsNothing(OrderCheck check)
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(Paid(OrderA, check));
            rig.Answer(Listed(SkuState.Unconfirmed, OrderA, check), Listed(SkuState.Owned, OrderB, check));
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);
            Assert.AreEqual(string.Empty, rig.Journal);
            CollectionAssert.IsEmpty(rig.FetchesUpTo(1000), "an order the right refused is not waited for");
        }

        [Test]
        public void WhatProvesNothing_KeepsTheRight()
        {
            var storage = new Storage();
            Rig rig = Bought(storage);
            string journal = rig.Journal;

            rig.Answer(NothingListed(), StoreEvent.PurchasesFailed("no list"), StoreEvent.ProductsFailed(new[] { Sku }, "no answer"));
            rig.Answer(StoreEvent.Unavailable("the connection was lost", retryable: true));
            Assert.IsTrue(rig.Right.Owned);
            Assert.AreEqual(OfferState.Owned, rig.Bridge.Offer);
            Assert.AreEqual(journal, rig.Journal, "nothing is taken back: the port proves no revoke");
            Assert.IsTrue(new Rig(storage).Right.Owned);
        }

        [Test]
        public void TemporaryErrors_GrantNothing_AndDeliverNothing()
        {
            Rig rig = Selling();
            StoreEvent[] errors =
            {
                StoreEvent.Failed(Sku, PurchaseFailure.Unknown, "an error", retryable: true),
                StoreEvent.Failed(Sku, PurchaseFailure.StoreUnavailable, "no billing", retryable: false),
                StoreEvent.Failed(Sku, PurchaseFailure.Busy, "another purchase", retryable: true),
                StoreEvent.Cancelled(Sku),
                StoreEvent.Unavailable("the connection was lost", retryable: true),
                StoreEvent.PurchasesFailed("no list"),
            };
            foreach (StoreEvent error in errors)
            {
                rig.Bridge.Buy();
                rig.Answer(error);
                Assert.IsFalse(rig.Right.Owned, error.Kind.ToString());
            }

            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);
            Assert.AreEqual(string.Empty, rig.Journal);
        }

        [Test]
        public void AlreadyOwned_FetchesAndRestoresFromTheOrderThatComes()
        {
            Rig rig = Selling();
            Assert.IsTrue(rig.Bridge.Buy());
            rig.Answer(StoreEvent.Failed(Sku, PurchaseFailure.AlreadyOwned, "owned", retryable: false));
            Assert.IsFalse(rig.Right.Owned);
            Assert.AreEqual(10, rig.Bridge.FetchDue);

            rig.At(10);
            Assert.AreEqual(1, rig.Fake.Refreshes);
            rig.Answer(Listed(SkuState.Owned, OrderA));
            Assert.IsTrue(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(0, rig.Delivered);
        }

        [Test]
        public void NoStore_AnswersUnavailable_AndIsNotAskedAgainAndAgain()
        {
            var bridge = new PurchaseBridge(new NoStore("this build carries no store"), new PurchaseRight(new Storage(), StoreSource.Fixture, Sku), s_timing)
            {
                OfferOn = true,
            };
            bridge.Start();
            bridge.Tick(0);
            Assert.AreEqual(OfferState.Unavailable, bridge.Offer);
            Assert.IsFalse(bridge.Buy());
            Assert.AreEqual(double.PositiveInfinity, bridge.FetchDue, "no retry of a store that cannot answer");

            bridge.Resume();
            Assert.AreEqual(10, bridge.FetchDue);
            bridge.Tick(10);
            bridge.Tick(0);
            Assert.AreEqual(double.PositiveInfinity, bridge.FetchDue);
            Assert.IsFalse(bridge.Right.Owned);
        }

        [Test]
        public void ResumesInARow_FetchAtMostOncePerPause()
        {
            var rig = new Rig(new Storage());
            rig.At(1);
            rig.Bridge.Resume();
            rig.Bridge.Resume();
            rig.At(5);
            Assert.AreEqual(0, rig.Fake.Refreshes);
            rig.At(10);
            Assert.AreEqual(1, rig.Fake.Refreshes);

            rig.Bridge.Resume();
            rig.At(15);
            Assert.AreEqual(1, rig.Fake.Refreshes);
            rig.At(20);
            Assert.AreEqual(2, rig.Fake.Refreshes);
            rig.At(100);
            Assert.AreEqual(2, rig.Fake.Refreshes, "none unasked");
        }

        [Test]
        public void AnotherProductsEvents_AreNotThisRightsBusiness()
        {
            Rig rig = Selling();
            const string other = "fixture.other";
            rig.Answer(
                StoreEvent.Paid(new StoreOrder(OrderB, other, OrderCheck.Verified, null, null, false)),
                StoreEvent.ProductsOf(Array.Empty<StoreProduct>(), new[] { other }),
                StoreEvent.PurchasesOf(new StoreSnapshot(new[] { new SnapshotItem(other, SkuState.Owned, OrderB, OrderCheck.Verified) })),
                StoreEvent.AwaitingPayment(other));
            Assert.IsFalse(rig.Right.Owned);
            Assert.IsEmpty(rig.Fake.Confirms);
            Assert.AreEqual(OfferState.Buyable, rig.Bridge.Offer);
        }

        [Test]
        public void ADefaultTiming_IsRefused()
        {
            Assert.Throws<ArgumentException>(() => new PurchaseBridge(new FakeStore(), new PurchaseRight(new Storage(), StoreSource.Fixture, Sku), default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PurchaseTiming(10, 5, 30));
        }
    }
}
