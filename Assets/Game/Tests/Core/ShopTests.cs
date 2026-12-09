using System.Collections.Generic;
using System.IO;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class ShopTests
    {
        private static readonly string FirstDone = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();
        private static readonly string SecondDone = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();
        private static readonly string ThirdDone = new CauldronSnapshot(1, CauldronPhase.Result, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", "- - @ =EE+2", true, true).ToJson();

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();

            public string FailOnce;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (FailOnce == key)
                {
                    FailOnce = null;
                    throw new IOException("the disk is full");
                }

                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private sealed class Moves : IShopActions
        {
            private readonly PotionCourse _course;

            public Moves(PotionCourse course)
            {
                _course = course;
            }

            public void StoryNext() => _course.First.Next();

            public void StorySkip() => _course.First.Skip();

            public void Accept() => _course.Order.Accept();

            public void NextOrder() => _course.Order.NextOrder();

            public void Replay() => _course.Order.Replay();

            public void Home() => _course.Home();
        }

        private static Storage Lessons()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            storage.Files[SecondPotion.Key] = SecondDone;
            storage.Files[ThirdPotion.Key] = ThirdDone;
            return storage;
        }

        private static string TobiasResult(string stars)
        {
            OrderCard card = OrderBook.First;
            return new OrderSnapshot(OrderSnapshot.Version, card.OrderId, 1, OrderPhase.Result, 2, card.Brews[2].LayoutHash, "", "", "base,spark,binder",
                "base,spark,binder", card.ReceiptKey, stars, "0,0,0").ToJson();
        }

        private static string GretaAtSecondBrew()
        {
            OrderCard card = OrderBook.At(1);
            return new OrderSnapshot(OrderSnapshot.Version, card.OrderId, 1, OrderPhase.Field, 1, card.Brews[1].LayoutHash, card.Brews[1].Layout, "", "rose",
                "", "", "3", "0,0").ToJson();
        }

        private static ShopFlow Flow(PotionCourse course)
        {
            return new ShopFlow(course, course.History, course.Visits, new Moves(course), 1.5f, 1.3f, 2.8f);
        }

        [Test]
        public void TheHistoryKeepsTheBestWholeAttemptAndIgnoresRepeats()
        {
            var history = new OrderHistory(new Storage());
            Assert.AreEqual(HistoryWrite.Written, history.Record("TOBIAS-WARM", 1, new[] { 3, 2, 2 }));
            Assert.AreEqual(HistoryWrite.Unchanged, history.Record("TOBIAS-WARM", 1, new[] { 3, 2, 2 }), "the same result twice is one record");
            Assert.AreEqual(HistoryWrite.Unchanged, history.Record("TOBIAS-WARM", 1, new[] { 3, 3, 1 }), "an equal total changes nothing");
            Assert.AreEqual(HistoryWrite.Unchanged, history.Record("TOBIAS-WARM", 1, new[] { 1, 1, 1 }), "a worse attempt changes nothing");
            Assert.AreEqual(7, history.Find("TOBIAS-WARM", 1).Total);
            Assert.AreEqual(HistoryWrite.Written, history.Record("TOBIAS-WARM", 1, new[] { 3, 3, 2 }));
            CollectionAssert.AreEqual(new[] { 3, 3, 2 }, history.Find("TOBIAS-WARM", 1).Stars, "a better attempt replaces all three, not the best of each");
            Assert.AreEqual(1, history.Records.Count);
        }

        [Test]
        public void AnAttemptWithNoScoreIsKeptOnlyWhenNothingIsKnown()
        {
            var history = new OrderHistory(new Storage());
            Assert.AreEqual(HistoryWrite.Written, history.Record("GRETA-LOVE", 1, new[] { 0, 0, 0 }));
            Assert.IsFalse(history.Find("GRETA-LOVE", 1).Rated);
            Assert.AreEqual(HistoryWrite.Written, history.Record("GRETA-LOVE", 1, new[] { 2, 2, 2 }), "a score replaces no score");
            Assert.AreEqual(HistoryWrite.Unchanged, history.Record("GRETA-LOVE", 1, new[] { 0, 0, 0 }), "no score never replaces a score");
            Assert.AreEqual(6, history.Find("GRETA-LOVE", 1).Total);
        }

        [Test]
        public void TheHistoryComesBackFromItsSaveOrItsBackup()
        {
            var storage = new Storage();
            new OrderHistory(storage).Record("TOBIAS-WARM", 1, new[] { 3, 2, 2 });
            Assert.AreEqual(LessonLoad.Save, new OrderHistory(storage).Loaded);
            storage.Files[OrderHistory.Key] = "not a history";
            var fromBackup = new OrderHistory(storage);
            Assert.AreEqual(LessonLoad.Backup, fromBackup.Loaded);
            Assert.AreEqual(7, fromBackup.Find("TOBIAS-WARM", 1).Total);
            storage.Files[OrderHistory.Key + "-backup"] = "neither";
            var broken = new OrderHistory(storage);
            Assert.AreEqual(LessonLoad.Broken, broken.Loaded);
            Assert.IsNull(broken.Find("TOBIAS-WARM", 1), "nothing is made up for a history that cannot be read");
            broken.Record("GRETA-LOVE", 1, new[] { 1, 2, 3 });
            Assert.AreEqual("not a history", storage.Files[OrderHistory.Key + "-damaged"], "the broken copy is kept aside, not wiped");
        }

        [Test]
        public void AFailedWriteKeepsTheRecordAndWaitsForItsRetry()
        {
            var storage = new Storage { FailOnce = OrderHistory.Key };
            var history = new OrderHistory(storage);
            Assert.AreEqual(HistoryWrite.Failed, history.Record("TOBIAS-WARM", 1, new[] { 3, 2, 2 }));
            Assert.IsTrue(history.SaveFailed);
            Assert.AreEqual(7, history.Find("TOBIAS-WARM", 1).Total, "the result stays readable");
            Assert.IsTrue(history.Retry());
            Assert.AreEqual(7, new OrderHistory(storage).Find("TOBIAS-WARM", 1).Total);
        }

        [Test]
        public void AVisitSeenStaysSeen()
        {
            var storage = new Storage();
            var visits = new VisitLog(storage);
            Assert.IsTrue(visits.Mark(VisitMark.Request, "TOBIAS-WARM", 1));
            Assert.IsFalse(visits.Mark(VisitMark.Request, "TOBIAS-WARM", 1));
            var again = new VisitLog(storage);
            Assert.IsTrue(again.Seen(VisitMark.Request, "TOBIAS-WARM", 1));
            Assert.IsFalse(again.Seen(VisitMark.Handover, "TOBIAS-WARM", 1));
            Assert.IsFalse(again.Seen(VisitMark.Request, "GRETA-LOVE", 1));
        }

        [Test]
        public void TheMapReadsTheOrderNowAndTheHistory()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            var trail = new OrderTrail();
            trail.Fill(course.Order, course.History);
            Assert.AreEqual(TrailState.Done, trail.Nodes[0].State);
            Assert.AreEqual(7, trail.Nodes[0].Total, "the saved result's own score, not an example");
            Assert.AreEqual(TrailState.Now, trail.Nodes[1].State, "after Tobias's result Greta is now");
            Assert.AreEqual(TrailState.Next, trail.Nodes[2].State);
            Assert.AreEqual(TrailState.Locked, trail.Nodes[3].State);
            Assert.AreEqual(1, trail.DoneCount);
            Assert.AreEqual(1, trail.Current);
        }

        [Test]
        public void AnOldSaveShowsDoneWithNoScoreAndTheBrewItIsAt()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = GretaAtSecondBrew();
            var course = new PotionCourse(storage, false);
            var trail = new OrderTrail();
            trail.Fill(course.Order, course.History);
            Assert.AreEqual(TrailState.Unscored, trail.Nodes[0].State, "Tobias was done before stars were kept: no score, not a zero");
            Assert.AreEqual(TrailState.Underway, trail.Nodes[1].State);
            Assert.AreEqual(2, trail.Nodes[1].Brew);
            Assert.AreEqual(TrailState.Next, trail.Nodes[2].State);
            Assert.AreEqual(TrailState.Locked, trail.Nodes[3].State);
        }

        [Test]
        public void BeforeTheFirstOrderTobiasIsNow()
        {
            var course = new PotionCourse(Lessons(), false);
            var trail = new OrderTrail();
            trail.Fill(course.Order, course.History);
            Assert.AreEqual(TrailState.Now, trail.Nodes[0].State);
            Assert.AreEqual(TrailState.Next, trail.Nodes[1].State);
            Assert.AreEqual(TrailState.Locked, trail.Nodes[2].State);
            Assert.AreEqual(0, trail.DoneCount);
        }

        [Test]
        public void TheFirstArrivalIsThreeFramesOverTheStory()
        {
            var course = new PotionCourse(new Storage(), false);
            ShopFlow flow = Flow(course);
            course.Begin();
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.ArrivalLetter, flow.Scene);
            Assert.IsTrue(flow.TryStoryNext());
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.ArrivalDoor, flow.Scene);
            Assert.IsTrue(flow.TryEnterShop());
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.ArrivalInside, flow.Scene, "Jasper's two lines at the door are one page");
            Assert.IsTrue(flow.TryHelp());
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.None, flow.Scene);
            Assert.AreEqual(PotionScreen.Lesson, course.First.Screen, "the first lesson begins as it did");
        }

        [Test]
        public void AVisitGoesFromTheKnockToTheRequestAndItsAcceptOpensTheField()
        {
            var course = new PotionCourse(Lessons(), false);
            ShopFlow flow = Flow(course);
            course.Order.StartRequest();
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.Knock, flow.Scene);
            Assert.IsTrue(flow.TryTalk());
            Assert.AreEqual(ShopScene.Door, flow.Scene);
            flow.Tick(1.6f);
            Assert.AreEqual(ShopScene.Counter, flow.Scene);
            flow.Tick(1.4f);
            Assert.AreEqual(ShopScene.Request, flow.Scene);
            Assert.IsTrue(flow.TryLeaveRequest());
            Assert.AreEqual(ShopScene.Waiting, flow.Scene);
            Assert.IsTrue(flow.TryOpenMap());
            Assert.IsTrue(flow.TryCloseMap());
            Assert.AreEqual(ShopScene.Waiting, flow.Scene, "the map closes back into the shop it was opened from, the request kept");
            Assert.IsTrue(flow.TryReturnToRequest());
            Assert.IsTrue(flow.TryAccept());
            flow.Tick(0f);
            Assert.AreEqual(OrderScreen.Field, course.Order.Screen);
            Assert.AreEqual(ShopScene.None, flow.Scene, "the field is the path's own");
        }

        [Test]
        public void ASeenVisitGoesStraightToItsRequest()
        {
            Storage storage = Lessons();
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            course.Order.StartRequest();
            flow.Tick(0f);
            flow.TryTalk();
            flow.TrySkipVisit();
            Assert.AreEqual(ShopScene.Request, flow.Scene);
            var again = new PotionCourse(storage, false);
            ShopFlow flowAgain = Flow(again);
            flowAgain.Entered();
            flowAgain.Tick(0f);
            Assert.AreEqual(OrderScreen.Request, again.Order.Screen);
            Assert.AreEqual(ShopScene.Request, flowAgain.Scene, "a cold start does not play the scene again");
        }

        [Test]
        public void TheResultHandsThePotionOverOnceAndKeepsItsScore()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.Handover, flow.Scene);
            flow.Tick(3f);
            Assert.AreEqual(ShopScene.Result, flow.Scene);
            Assert.AreEqual(7, course.History.Find(OrderBook.First.OrderId, 1).Total);
            var again = new PotionCourse(storage, false);
            ShopFlow flowAgain = Flow(again);
            flowAgain.Tick(0f);
            Assert.AreEqual(ShopScene.Result, flowAgain.Scene, "a result shown again does not hand the potion over again");
        }

        [Test]
        public void TheMapAfterTobiasReturnsToHisResultAndLeadsToGreta()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.TryOpenMap());
            Assert.IsTrue(flow.TryNode(3));
            Assert.AreEqual(3, flow.NoteNode, "the locked pilgrim says why");
            Assert.IsTrue(flow.MapOpen, "and the map stays");
            Assert.IsTrue(flow.Back());
            Assert.AreEqual(-1, flow.NoteNode);
            Assert.IsTrue(flow.TryNode(0));
            Assert.AreEqual(0, flow.RecordNode, "Tobias's record");
            Assert.IsTrue(flow.TryCloseMap());
            Assert.IsTrue(flow.TryCloseMap());
            Assert.IsFalse(flow.MapOpen);
            Assert.AreEqual(ShopScene.Result, flow.Scene, "back to the result the map was opened from");
            Assert.IsTrue(flow.TryOpenMap());
            Assert.IsTrue(flow.TryNode(1), "Greta's node is the map's goal");
            flow.Tick(0f);
            Assert.AreEqual(OrderBook.At(1).OrderId, course.Order.Card.OrderId);
            Assert.AreEqual(ShopScene.Door, flow.Scene, "her visit begins at the door");
            Assert.AreEqual(7, course.History.Find(OrderBook.First.OrderId, 1).Total, "Tobias's score kept before his save became Greta's");
        }

        [Test]
        public void GretaComesFromTheDoorStraightToHerRequestAndTobiasByTheCounter()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.TryNextGuest());
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.Door, flow.Scene);
            flow.Tick(1.6f);
            Assert.AreEqual(ShopScene.Request, flow.Scene, "G1 → G3, with no cut to the counter; Tobias's is in the test before");
            Assert.IsTrue(course.Visits.Seen(VisitMark.Request, OrderBook.At(1).OrderId, 1));
        }

        [Test]
        public void GretasSkipEndsAtHerOwnRequest()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.TryNextGuest());
            flow.Tick(0f);
            Assert.IsTrue(flow.TrySkipVisit());
            Assert.AreEqual(ShopScene.Request, flow.Scene);
            Assert.AreEqual(OrderBook.At(1).OrderId, course.Order.Card.OrderId);
            Assert.IsTrue(flow.TryLeaveRequest());
            Assert.IsTrue(flow.TryOpenMap());
            Assert.IsTrue(flow.Back());
            Assert.AreEqual(ShopScene.Waiting, flow.Scene, "back to Greta waiting, not to Tobias's result");
        }

        [Test]
        public void AnOldSaveGoesOnAtTheSameGuestAndBrew()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = GretaAtSecondBrew();
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Entered();
            flow.Tick(0f);
            Assert.AreEqual(ShopScene.Underway, flow.Scene);
            Assert.IsTrue(flow.TryOpenMap());
            Assert.AreEqual(TrailState.Unscored, flow.Trail.Nodes[0].State);
            Assert.IsTrue(flow.TryMapGoal());
            Assert.AreEqual(ShopScene.None, flow.Scene);
            Assert.AreEqual(OrderBook.At(1).OrderId, course.Order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Field, course.Order.Screen);
            Assert.AreEqual(1, course.Order.BatchIndex, "the same attempt, at brew 2");
        }

        [Test]
        public void TheNextOrderWaitsWhileTheHistoryCannotBeWritten()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            storage.FailOnce = OrderHistory.Key;
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.HistoryFailed);
            Assert.IsFalse(flow.TryNextGuest(), "Tobias's result is not given up for Greta's request");
            Assert.AreEqual(OrderBook.First.OrderId, course.Order.Card.OrderId);
            Assert.IsTrue(flow.TryRetryHistory());
            Assert.IsTrue(flow.TryNextGuest());
        }

        [Test]
        public void TheWayToTheShopLeavesACardOrTheMapAtOnceAndBackGoesOneStep()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("3,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.TryOpenMap());
            Assert.IsTrue(flow.TryNode(0));
            Assert.IsTrue(flow.Back());
            Assert.IsTrue(flow.MapOpen, "the back key closes the record into the map");
            Assert.IsTrue(flow.TryNode(0));
            Assert.IsTrue(flow.TryLeaveMap());
            Assert.IsFalse(flow.MapOpen, "«В лавку» leaves the record and the map together");
            Assert.AreEqual(-1, flow.RecordNode);
            Assert.AreEqual(ShopScene.Result, flow.Scene);

            Assert.IsTrue(flow.TryNextGuest());
            flow.Tick(0f);
            flow.TrySkipVisit();
            Assert.IsTrue(flow.TryDetails());
            Assert.IsTrue(flow.TryLeaveCard());
            Assert.AreEqual(ShopScene.Waiting, flow.Scene, "«В лавку» over Greta's card: the shop, Greta waiting");
            Assert.IsFalse(flow.TryLeaveCard());
        }

        [Test]
        public void BrewingAgainOpensTheSameVisitorsRequestWithNoKnock()
        {
            Storage storage = Lessons();
            storage.Files[PotionOrder.Key] = TobiasResult("2,2,2");
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Tick(0f);
            flow.TrySkipHandover();
            Assert.IsTrue(flow.TryAgain());
            flow.Tick(0f);
            Assert.AreEqual(OrderScreen.Request, course.Order.Screen);
            Assert.AreEqual(ShopScene.Request, flow.Scene, "Tobias is still at the counter");
            Assert.AreEqual(6, course.History.Find(OrderBook.First.OrderId, 1).Total, "the attempt before kept");
        }

        [Test]
        public void TheNextGuestIsNamedWithoutDealingTheOrder()
        {
            for (int n = 0; n < 16; n++)
            {
                Assert.AreEqual(OrderBook.At(n).Who, OrderBook.WhoAt(n), "order " + n);
            }
        }

        [Test]
        public void AVisitorAfterGretaAsksOnThePathsCardAndIsAnsweredInTheShop()
        {
            Storage storage = Lessons();
            OrderCard konrad = OrderBook.At(2);
            storage.Files[PotionOrder.Key] = new OrderSnapshot(OrderSnapshot.Version, konrad.OrderId, 1, OrderPhase.Request, 0, konrad.Brews[0].LayoutHash, "", "", "",
                "", "", "", "").ToJson();
            var course = new PotionCourse(storage, false);
            ShopFlow flow = Flow(course);
            flow.Entered();
            flow.Tick(0f);
            Assert.IsFalse(flow.Staged);
            Assert.AreEqual(ShopScene.None, flow.Scene, "Konrad asks on the path's own card, with his portrait and his words");

            storage.Files[PotionOrder.Key] = new OrderSnapshot(OrderSnapshot.Version, konrad.OrderId, 1, OrderPhase.Result, 2, konrad.Brews[2].LayoutHash, "", "",
                "herb,spring,heather", "herb,spring,heather", konrad.ReceiptKey, "3,3,2", "0,0,0").ToJson();
            var done = new PotionCourse(storage, false);
            ShopFlow answered = Flow(done);
            answered.Tick(0f);
            Assert.AreEqual(ShopScene.Result, answered.Scene, "his result in the shop, with no hand-over of a figure he does not have");
            Assert.AreEqual(8, done.History.Find(konrad.OrderId, 1).Total);
            Assert.IsTrue(answered.TryNextGuest());
            answered.Tick(0f);
            Assert.AreEqual(OrderBook.At(3).OrderId, done.Order.Card.OrderId);
            Assert.AreEqual(ShopScene.None, answered.Scene, "the pilgrim asks on the path's card too");
        }
    }
}
