using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class OrderBookTests
    {
        private const int Checked = 40;

        private static readonly string FirstDone = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();
        private static readonly string SecondDone = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();
        private static readonly string ThirdDone = new CauldronSnapshot(1, CauldronPhase.Result, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", "- - @ =EE+2", true, true).ToJson();

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text) => Files[key] = text;

            public void Delete(string key) => Files.Remove(key);
        }

        private static string Data(string file, [CallerFilePath] string here = "") =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Data", file));

        private static Storage AfterThird()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            storage.Files[SecondPotion.Key] = SecondDone;
            storage.Files[ThirdPotion.Key] = ThirdDone;
            return storage;
        }

        private static void PlayToResult(PotionOrder order)
        {
            order.Accept();
            for (int brew = 0; brew < PotionOrder.BatchCount; brew++)
            {
                Assert.AreEqual(OrderScreen.Field, order.Screen);
                var solver = new Solver(order.Field.Puzzle.State, 100000);
                Assert.AreEqual(SolveStatus.Solved, solver.Run());
                foreach (Move move in solver.Solution)
                {
                    Assert.AreEqual(TapKind.Selected, order.Tap(move.From).Kind);
                    Assert.AreEqual(TapKind.Poured, order.Tap(move.To).Kind);
                    order.PourShown();
                }

                Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
                order.Next();
            }

            Assert.AreEqual(OrderScreen.Ritual, order.Screen);
            for (int flask = 0; flask < PotionOrder.BatchCount; flask++)
            {
                Assert.IsTrue(order.PourIn(flask));
                order.PourInShown();
            }

            Assert.IsTrue(order.Seal());
            order.RevealShown();
            Assert.AreEqual(OrderScreen.Result, order.Screen);
        }

        [Test]
        public void EveryOrderHasThreeSolvableBrewsOfThreeEssencesWithTheirTrueShortestSolutions()
        {
            for (int n = 0; n < Checked; n++)
            {
                OrderCard card = OrderBook.At(n);
                Assert.AreEqual(n, card.Number);
                Assert.AreEqual(3, card.Brews.Count);
                Assert.AreEqual(3, card.Brews.Select(b => b.Id).Distinct().Count());
                Assert.AreEqual(3, card.Brews.Select(b => b.Essence).Distinct().Count());
                foreach (OrderBrew brew in card.Brews)
                {
                    var start = PuzzleState.Decode(brew.Layout, PotionOrder.Capacity);
                    Assert.IsFalse(start.IsWon);
                    Assert.AreEqual(SolveStatus.Solved, Solver.Solve(start, 100000));
                    Assert.AreEqual(brew.Shortest, OrderBook.ShortestOf(brew.Layout, PotionOrder.Capacity));
                    Assert.That(brew.Essence, Is.InRange(PuzzleState.Red, PuzzleState.Orange));
                }
            }
        }

        [Test]
        public void TheFirstOrderIsTobiasesAsItWas()
        {
            OrderCard tobias = OrderBook.At(0);
            Assert.AreEqual(OrderBook.First.OrderId, tobias.OrderId);
            Assert.AreEqual("TOBIAS-WARM", tobias.OrderId);
            Assert.AreEqual("TOBIAS-WARM/r1", tobias.ReceiptKey);
            Assert.AreEqual(new[] { "base", "spark", "binder" }, tobias.Brews.Select(b => b.Id));
            Assert.AreEqual(new[] { 7, 3, 3 }, tobias.Brews.Select(b => b.Shortest));
            Assert.AreEqual(new[] { "order_batch_0", "order_batch_1", "order_batch_2" }, tobias.Brews.Select(b => b.Name));
        }

        private static readonly string[] Everyone =
        {
            "visitor_shepherd", "visitor_baker", "visitor_hunter", "visitor_stranger", "visitor_woodcutter", "visitor_miller", "visitor_redcap", "visitor_frog",
        };

        [Test]
        public void TheHandmadeOrdersGrowLongerAndThenTheVisitorsComeBackInTurn()
        {
            Assert.AreEqual(new[] { "TOBIAS-WARM", "GRETA-LOVE", "KONRAD-HEAL", "PILGRIM-SILVER" }, Enumerable.Range(0, OrderBook.Handmade).Select(n => OrderBook.At(n).OrderId));
            int[] totals = Enumerable.Range(0, OrderBook.Handmade).Select(n => OrderBook.At(n).Brews.Sum(b => b.Shortest)).ToArray();
            Assert.AreEqual(totals.OrderBy(t => t).ToArray(), totals);
            Assert.AreEqual(new[] { 13, 17, 19, 22 }, totals);

            OrderPotion[] potions = new[] { OrderPotion.Warm, OrderPotion.Love, OrderPotion.Heal, OrderPotion.Silver };
            for (int n = 0; n < Checked; n++)
            {
                OrderCard card = OrderBook.At(n);
                Assert.AreEqual(Everyone[n < 8 ? n : (n - 8) % 8], card.Visitor);
                Assert.AreEqual(potions[n % 4], card.Potion);
                if (n >= OrderBook.Handmade)
                {
                    foreach (OrderBrew b in card.Brews)
                    {
                        Assert.That(b.Shortest, Is.InRange(5, 10));
                    }
                }
            }
        }

        [TestCase(4, "BCCA cabC - =BBAA", "ACCA AABB - @ =DD", "CABB CBAB - =AACC")]
        [TestCase(10, "BACC abaA - =BBCC", "CACA BBAA - -#A @ =DD", "ACBC BCAA - @ =DDEE")]
        [TestCase(23, "abaA bcaC - =CCBB", "AABB ACCA -#A - @ =AADD", "ABCB AABC - @ =DDFF")]
        public void TheEndlessOrdersFieldsStayTheSameFromBuildToBuild(int number, string a, string b, string c)
        {
            Assert.AreEqual(new[] { a, b, c }, OrderBook.At(number).Brews.Select(brew => brew.Layout));
        }

        [Test]
        public void ASealComesOnEveryOrderFromTheThirdAfterThePilgrimsAndCanBeBroken()
        {
            for (int n = 0; n < Checked; n++)
            {
                IReadOnlyList<OrderBrew> brews = OrderBook.At(n).Brews;
                var seals = brews.Select(b => PuzzleState.Decode(b.Layout, PotionOrder.Capacity)).SelectMany(state => Enumerable.Range(0, state.BottleCount).Where(state.IsClosed).Select(b => (state, b))).ToList();
                if (n < OrderBook.Handmade + 2)
                {
                    Assert.IsEmpty(seals);
                    continue;
                }

                Assert.AreEqual(1, seals.Count());
                (PuzzleState field, int flask) = seals.Single();
                Assert.IsFalse(PuzzleState.Decode(brews[0].Layout, PotionOrder.Capacity).HasLids);
                int color = field.LidColor(flask);
                int inside = Enumerable.Range(0, field.Size(flask)).Count(i => field.ColorAt(flask, i) == color);
                Assert.IsTrue(field.ColorCounts()[color] - inside >= PotionOrder.Capacity, $"order {n}: the seal of {color} cannot be broken");
            }
        }

        [Test]
        public void FogComesOverTheFirstBrewOfEveryOrderAfterThePilgrims()
        {
            for (int n = 0; n < OrderBook.Handmade; n++)
            {
                foreach (OrderBrew brew in OrderBook.At(n).Brews)
                {
                    Assert.IsFalse(PuzzleState.Decode(brew.Layout, PotionOrder.Capacity).HasHidden);
                }
            }

            for (int n = OrderBook.Handmade; n < Checked; n++)
            {
                IReadOnlyList<OrderBrew> brews = OrderBook.At(n).Brews;
                var state = PuzzleState.Decode(brews[0].Layout, PotionOrder.Capacity);
                var fogged = Enumerable.Range(0, state.BottleCount).Where(b => Enumerable.Range(0, state.Size(b)).Any(i => state.HiddenAt(b, i))).ToList();
                Assert.That(fogged.Count, Is.InRange(1, n == OrderBook.Handmade ? 1 : 2));
                foreach (int flask in fogged)
                {
                    int size = state.Size(flask);
                    Assert.IsFalse(state.HiddenAt(flask, size - 1));
                    foreach (int i in Enumerable.Range(0, size - 1))
                    {
                        Assert.IsTrue(state.HiddenAt(flask, i));
                    }
                }

                Assert.IsFalse(PuzzleState.Decode(brews[1].Layout, PotionOrder.Capacity).HasHidden);
                Assert.IsFalse(PuzzleState.Decode(brews[2].Layout, PotionOrder.Capacity).HasHidden);
            }
        }

        [Test]
        public void EveryEndlessOrderMixesInTheCauldronAndFromTheTenthTwoMixesShareAVial()
        {
            for (int n = OrderBook.Handmade; n < Checked; n++)
            {
                IReadOnlyList<OrderBrew> brews = OrderBook.At(n).Brews;
                StringAssert.Contains("@", brews[1].Layout);
                Assert.IsFalse(PuzzleState.IsPrimary(brews[1].Essence));
                string vial = brews[2].Layout.Split(' ').Single(t => t.StartsWith('='));
                int mixes = vial.Skip(1).Count(letter => !PuzzleState.IsPrimary(letter - 'A'));
                Assert.AreEqual(n >= 10 ? 4 : 0, mixes);
            }
        }

        [Test]
        public void AnOrderIsFoundAgainByItsIdWithTheSameFields()
        {
            for (int n = 0; n < Checked; n++)
            {
                OrderCard card = OrderBook.At(n);
                OrderCard found = OrderBook.Find(card.OrderId);
                Assert.IsNotNull(found);
                Assert.AreEqual(card.Number, found!.Number);
                Assert.AreEqual(card.Brews.Select(b => b.Layout), found.Brews.Select(b => b.Layout));
            }

            foreach (string id in new[] { "OTHER", "VILLAGE-2", "VILLAGE-04", "VILLAGE-", "VILLAGE--5", "" })
            {
                Assert.IsNull(OrderBook.Find(id));
            }
        }

        [Test]
        public void EveryWordOfTheBookIsInTheTableInBothLanguages()
        {
            var rows = Csv.Parse(Data("Localization.csv")).Skip(1).ToDictionary(r => r[0]);
            for (int n = 0; n < 24; n++)
            {
                OrderCard card = OrderBook.At(n);
                var keys = new List<string> { card.Visitor, card.Who, card.Title, card.Heading, card.Request, card.Thanks, card.Ready };
                keys.AddRange(card.Brews.SelectMany(b => new[] { b.Name, b.Done }));
                foreach (string key in keys)
                {
                    Assert.IsTrue(rows.TryGetValue(key, out List<string> row), key + " is not in the table");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(row![1]), key + " has no English");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(row[2]), key + " has no Russian");
                }
            }
        }

        [Test]
        public void TheNextOrderFollowsTheResultWithItsRequestAndOneSaveAndTheLessonsStay()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            Assert.AreEqual("TOBIAS-WARM", order.Card.OrderId);
            PlayToResult(order);
            Assert.AreEqual(3, order.OrderStars);

            order.NextOrder();
            Assert.AreEqual(OrderScreen.Request, order.Screen);
            Assert.AreEqual("GRETA-LOVE", order.Card.OrderId);
            Assert.IsEmpty(order.Completed);
            Assert.IsEmpty(order.Stars);
            Assert.AreEqual(PotionOrder.HintBudget, order.HintsLeft);
            Assert.AreEqual("GRETA-LOVE", OrderSnapshot.Parse(storage.Files[PotionOrder.Key]).OrderId);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(ThirdDone, storage.Files[ThirdPotion.Key]);

            var again = new PotionCourse(storage, true);
            Assert.AreEqual(CourseStart.Continue, again.StartKind);
            Assert.AreEqual("GRETA-LOVE", again.Order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Request, again.Order.Screen);
        }

        [Test]
        public void EachVillagersOrderPlaysThroughLikeTheFirstOneAfterAnother()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            for (int n = 0; n < 17; n++)
            {
                Assert.AreEqual(OrderBook.At(n).OrderId, order.Card.OrderId);
                PlayToResult(order);
                Assert.That(order.OrderStars, Is.InRange(1, 3));
                Assert.IsTrue(order.Rated);
                Assert.IsFalse(order.SaveFailed);
                Assert.AreEqual(order.Card.ReceiptKey, order.Receipt);
                order.NextOrder();
            }

            Assert.AreEqual("VILLAGE-17", order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Request, order.Screen);
        }

        [Test]
        public void AnEndlessOrdersFieldOpensAgainInANewProcess()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            for (int n = 0; n < 5; n++)
            {
                PlayToResult(order);
                order.NextOrder();
            }

            Assert.AreEqual("VILLAGE-5", order.Card.OrderId);
            order.Accept();
            var move = new Solver(order.Field.Puzzle.State, 100000);
            Assert.AreEqual(SolveStatus.Solved, move.Run());
            order.Tap(move.Solution[0].From);
            order.Tap(move.Solution[0].To);
            order.PourShown();
            string position = order.Field.Position;

            PotionOrder again = new PotionCourse(storage, true).Order;
            Assert.AreEqual("VILLAGE-5", again.Card.OrderId);
            Assert.AreEqual(OrderScreen.Field, again.Screen);
            Assert.AreEqual(position, again.Field.Position);
            Assert.AreEqual(1, again.Field.Moves);
        }

        [Test]
        public void BrewAgainOnAVillagersResultKeepsTheVillager()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            PlayToResult(order);
            order.NextOrder();
            PlayToResult(order);
            order.Replay();
            Assert.AreEqual("GRETA-LOVE", order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Request, order.Screen);
            Assert.IsEmpty(order.Completed);
        }

        [Test]
        public void TheNextOrderIsOnlyOnTheResult()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            order.NextOrder();
            Assert.AreEqual("TOBIAS-WARM", order.Card.OrderId);
            order.Accept();
            order.NextOrder();
            Assert.AreEqual("TOBIAS-WARM", order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Field, order.Screen);
        }

        [Test]
        public void E1StartsAnewTheOrderTheBrokenSaveWasOfNotTheFirst()
        {
            Storage storage = AfterThird();
            OrderCard seventh = OrderBook.At(7);
            string stale = new OrderSnapshot(2, seventh.OrderId, seventh.Revision, OrderPhase.Field, 1, "a field dealt otherwise", "", "", "a", "", "", "3", "0").ToJson();
            storage.Files[PotionOrder.Key] = stale;
            storage.Files[PotionOrder.Key + "-backup"] = stale;

            PotionOrder order = new PotionCourse(storage, true).Order;
            Assert.AreEqual(OrderScreen.LoadFailed, order.Screen);
            order.RestartAfterLoadFailure();
            Assert.AreEqual("VILLAGE-7", order.Card.OrderId);
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual(0, order.BatchIndex);
            Assert.AreEqual(stale, storage.Files[PotionOrder.Key + "-damaged"]);
        }

        [Test]
        public void FourNewVillagersComeAfterThePilgrimThenAllEightComeBackTitledAsComeAgain()
        {
            foreach (OrderCard c in Enumerable.Range(0, OrderBook.Handmade).Select(OrderBook.At))
            {
                Assert.AreEqual(OrderVisit.Story, c.Visit);
                Assert.AreEqual(c.Who, c.Title);
            }

            for (int n = OrderBook.Handmade; n < 8; n++)
            {
                OrderCard card = OrderBook.At(n);
                Assert.AreEqual(OrderVisit.New, card.Visit);
                Assert.AreEqual(card.Who, card.Title);
                StringAssert.StartsWith("order_new_", card.Request);
                Assert.AreEqual(card.Request + "_thanks", card.Thanks);
            }

            Assert.AreEqual(new[] { "order_new_michel", "order_new_hans", "order_new_redcap", "order_new_frog" }, Enumerable.Range(4, 4).Select(n => OrderBook.At(n).Request));
            for (int n = 8; n < 24; n++)
            {
                OrderCard card = OrderBook.At(n);
                Assert.AreEqual(OrderVisit.Again, card.Visit);
                StringAssert.StartsWith("order_again_title_", card.Title);
                StringAssert.EndsWith("_" + ((n - 8) / 8 % 2), card.Request);
            }

            OrderCard tobias = OrderBook.At(8);
            Assert.AreEqual("order_again_title_tobias", tobias.Title);
            Assert.AreEqual("order_again_tobias_0", tobias.Request);
            Assert.AreEqual(9, tobias.Place);
            Assert.AreEqual("order_again_title_michel", OrderBook.At(12).Title);
            Assert.AreEqual("order_again_tobias_1", OrderBook.At(16).Request);
            Assert.AreEqual("order_again_frog_1", OrderBook.At(23).Request);
        }

        [Test]
        public void ARequestNamesFogAndThenASealAsNewUntilAFieldHasTaughtThem()
        {
            var meetings = new FirstMeetings(new Storage());
            var coaching = new Coaching(meetings);
            foreach (int n in Enumerable.Range(0, OrderBook.Handmade))
            {
                Assert.IsNull(coaching.NewIn(OrderBook.At(n)));
            }

            Assert.AreEqual(Meeting.Fog, coaching.NewIn(OrderBook.At(4)));
            Assert.AreEqual(Meeting.Fog, coaching.NewIn(OrderBook.At(4)));
            meetings.Meet(Meeting.Fog);
            Assert.IsNull(coaching.NewIn(OrderBook.At(5)));
            Assert.AreEqual(Meeting.Seal, coaching.NewIn(OrderBook.At(6)));
            meetings.Meet(Meeting.Seal);
            Assert.IsNull(coaching.NewIn(OrderBook.At(7)));
        }

        [Test]
        public void ASaveOfAnOrderNotInTheBookIsNoPlaceToGoBackTo()
        {
            Storage storage = AfterThird();
            OrderCard greta = OrderBook.At(1);
            storage.Files[PotionOrder.Key] = new OrderSnapshot(2, "VILLAGE-2", 1, OrderPhase.Request, 0, greta.Brews[0].LayoutHash, "", "", "", "", "", "", "").ToJson();
            Assert.AreEqual(OrderScreen.LoadFailed, new PotionCourse(storage, true).Order.Screen);

            storage.Files[PotionOrder.Key] = new OrderSnapshot(2, "KONRAD-HEAL", 1, OrderPhase.Request, 0, greta.Brews[0].LayoutHash, "", "", "", "", "", "", "").ToJson();
            Assert.AreEqual(OrderScreen.LoadFailed, new PotionCourse(storage, true).Order.Screen);
        }
    }
}
