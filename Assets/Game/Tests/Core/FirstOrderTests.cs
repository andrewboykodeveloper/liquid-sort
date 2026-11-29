using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class FirstOrderTests
    {
        private const string Base = "BCBB ABCA - =CCAA";
        private const string Spark = "AA C B @ =FF !F2";
        private const string Binder = "BCA B - =CB";

        private static readonly (int, int)[] BaseSolution = { (1, 2), (1, 3), (0, 1), (0, 3), (1, 0), (1, 2), (2, 3) };
        private static readonly (int, int)[] SparkSolution = { (1, 3), (0, 3), (3, 4) };
        private static readonly (int, int)[] BinderSolution = { (0, 2), (0, 3), (1, 3) };

        private static readonly string FirstDone = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();
        private static readonly string SecondDone = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();
        private static readonly string ThirdDone = new CauldronSnapshot(1, CauldronPhase.Result, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", "- - @ =EE+2", true, true).ToJson();

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public int Writes;

            public string FailOnce;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (FailOnce == key)
                {
                    FailOnce = null;
                    throw new IOException("the disk is full");
                }

                Writes++;
                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private static Storage AfterThird()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            storage.Files[SecondPotion.Key] = SecondDone;
            storage.Files[ThirdPotion.Key] = ThirdDone;
            return storage;
        }

        private static OrderSnapshot Saved(Storage storage) => OrderSnapshot.Parse(storage.Files[PotionOrder.Key]);

        private static string Save(OrderPhase phase, int index, string position, string undo, string completed, string poured, string receipt = "") =>
            new OrderSnapshot(1, OrderBook.First.OrderId, 1, phase, index, OrderBook.First.Brews[index].LayoutHash, position, undo, completed, poured, receipt).ToJson();

        private static PotionCourse ToField(Storage storage)
        {
            var course = new PotionCourse(storage, true);
            course.FirstOrderAfterThird();
            course.Order.Accept();
            return course;
        }

        private static void Pour(PotionOrder order, int from, int to)
        {
            Assert.AreEqual(TapKind.Selected, order.Tap(from).Kind);
            Assert.AreEqual(TapKind.Poured, order.Tap(to).Kind);
            order.PourShown();
        }

        private static void Solve(PotionOrder order, (int, int)[] moves)
        {
            foreach ((int from, int to) in moves)
            {
                Pour(order, from, to);
            }
        }

        private static PotionCourse ToRitual(Storage storage)
        {
            PotionCourse course = ToField(storage);
            PotionOrder order = course.Order;
            Solve(order, BaseSolution);
            order.Next();
            Solve(order, SparkSolution);
            order.Next();
            Solve(order, BinderSolution);
            order.Next();
            return course;
        }

        private static List<string> Reachable(string layout, out int dead)
        {
            var start = PuzzleState.Decode(layout, 4);
            var seen = new Dictionary<string, PuzzleState> { [start.Encode(4)] = start };
            var queue = new Queue<PuzzleState>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                PuzzleState state = queue.Dequeue();
                if (state.IsWon)
                {
                    continue;
                }

                for (int a = 0; a < state.BottleCount; a++)
                {
                    for (int b = 0; b < state.BottleCount; b++)
                    {
                        if (a == b || !state.CanPour(a, b))
                        {
                            continue;
                        }

                        PuzzleState next = state.Clone();
                        next.Pour(a, b);
                        if (seen.TryAdd(next.Encode(4), next))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            dead = seen.Values.Count(s => Solver.Solve(s, 100000) != SolveStatus.Solved);
            return seen.Keys.ToList();
        }

        [TestCase(0, Base, 34, 4)]
        [TestCase(1, Spark, 60, 5)]
        [TestCase(2, Binder, 18, 4)]
        public void TheBrewsAreTheOrdersAndTheCoreProvesThemAgain(int index, string layout, int reachable, int vessels)
        {
            Assert.AreEqual(layout, OrderBook.First.Brews[index].Layout);
            Assert.AreEqual(PotionSnapshot.Hash(layout), OrderBook.First.Brews[index].LayoutHash);
            var field = new FreeField(OrderBook.First.LevelOf(index));
            Assert.AreEqual(vessels, field.Puzzle.State.BottleCount);
            Assert.AreEqual(reachable, Reachable(layout, out int dead).Count);
            Assert.AreEqual(0, dead);
        }

        [Test]
        public void TheFieldsHaveTheRolesAndRecipesOfOrderJson()
        {
            PuzzleState spark = new FreeField(OrderBook.First.LevelOf(1)).Puzzle.State;
            Assert.AreEqual(new[] { 4, 4, 4, 2, 2 }, Enumerable.Range(0, 5).Select(spark.Capacity).ToArray());
            Assert.IsTrue(spark.IsMixer(3));
            Assert.IsTrue(spark.IsVial(4));
            Assert.AreEqual(new[] { PuzzleState.Orange, PuzzleState.Orange }, new[] { spark.RecipeAt(4, 0), spark.RecipeAt(4, 1) });
            PuzzleState baseField = new FreeField(OrderBook.First.LevelOf(0)).Puzzle.State;
            Assert.AreEqual(new[] { 2, 2, 0, 0 }, Enumerable.Range(0, 4).Select(i => baseField.RecipeAt(3, i)).ToArray());
            PuzzleState binder = new FreeField(OrderBook.First.LevelOf(2)).Puzzle.State;
            Assert.AreEqual(new[] { 2, 1 }, Enumerable.Range(0, 2).Select(i => binder.RecipeAt(3, i)).ToArray());
            Assert.AreEqual(new[] { PuzzleState.Yellow, PuzzleState.Orange, PuzzleState.Blue }, OrderBook.First.Brews.Select(b => b.Essence).ToArray());
        }

        [Test]
        public void TheThirdResultLeadsToTobiasSavedOnceAndTheLessonsStayAsTheyWere()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnThird);
            Assert.AreEqual(CourseStart.Order, course.StartKind);
            Assert.IsFalse(storage.Files.ContainsKey(PotionOrder.Key));

            course.FirstOrderAfterThird();
            Assert.IsTrue(course.OnOrder);
            Assert.IsFalse(course.OnThird);
            Assert.AreEqual(OrderScreen.Request, course.Order.Screen);
            Assert.AreEqual(OrderPhase.Request, Saved(storage).Phase);
            Assert.AreEqual("", Saved(storage).Position);

            course.Home();
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(OrderScreen.Request, course.Order.Screen);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(ThirdDone, storage.Files[ThirdPotion.Key]);
        }

        [Test]
        public void TheMenuAfterTheThirdResultOffersTheOrder()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.Home();
            Assert.AreEqual(CourseStart.Order, course.StartKind);
            course.Begin();
            Assert.AreEqual(OrderScreen.Request, course.Order.Screen);
        }

        [Test]
        public void TheThirdResultCanStillBeRepeated()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            course.Third.Repeat();
            Assert.AreEqual(CauldronScreen.Lesson, course.Third.Screen);
            Assert.IsFalse(storage.Files.ContainsKey(PotionOrder.Key));
        }

        [Test]
        public void AcceptingOpensTheFirstFieldAndEveryPourIsSavedWithItsHistory()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual(0, order.BatchIndex);
            Assert.AreEqual(Base, Saved(storage).Position);
            Assert.AreEqual("", Saved(storage).UndoStack);

            Pour(order, 1, 2);
            OrderSnapshot saved = Saved(storage);
            Assert.AreEqual("BCBB ABC A =CCAA", saved.Position);
            Assert.AreEqual(Base, saved.UndoStack);
            Assert.AreEqual(OrderPhase.Field, saved.Phase);
            Assert.AreEqual("", saved.Completed);
        }

        [Test]
        public void ThePlayerMayTakeAnyOpeningTheCoreAllows()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;

            Pour(order, 0, 2);
            Assert.AreEqual(OrderPhase.Field, Saved(storage).Phase);
            Assert.AreNotEqual(Base, Saved(storage).Position);

            Assert.AreEqual(TapKind.Selected, order.Tap(1).Kind);
            string before = order.Field.Position;
            Assert.AreEqual(TapKind.Refused, order.Tap(3).Kind);
            Assert.AreEqual(FieldNotice.Refused, order.Field.Notice);
            Assert.AreEqual(3, order.Field.RefusedVessel);
            Assert.AreEqual(before, order.Field.Position);
        }

        [Test]
        public void EachBrewDoneIsSavedWithItsResultAtOnceAndTheNextStartsClean()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Solve(order, BaseSolution.Take(6).ToArray());
            Assert.AreEqual(TapKind.Selected, order.Tap(2).Kind);
            Assert.AreEqual(TapKind.Poured, order.Tap(3).Kind);

            OrderSnapshot saved = Saved(storage);
            Assert.AreEqual(OrderPhase.BatchResult, saved.Phase);
            Assert.AreEqual("base", saved.Completed);
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            order.PourShown();
            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);

            order.Next();
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual(1, order.BatchIndex);
            saved = Saved(storage);
            Assert.AreEqual(Spark, saved.Position);
            Assert.AreEqual("", saved.UndoStack);
            Assert.AreEqual("base", saved.Completed);
            Assert.AreEqual(OrderBook.First.Brews[1].LayoutHash, saved.BatchLayoutHash);
        }

        [Test]
        public void UndoTakesBackOnePourOfThisBrewOnly()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Solve(order, BaseSolution);
            order.Next();
            Assert.IsFalse(order.CanUndo);
            Pour(order, 1, 3);
            Pour(order, 0, 3);
            Assert.IsTrue(order.Undo());
            Assert.AreEqual("AA - B @C =FF !F2", Saved(storage).Position);
            Assert.AreEqual(Spark, Saved(storage).UndoStack);
            Assert.AreEqual("base", Saved(storage).Completed);
            Assert.IsTrue(order.Undo());
            Assert.AreEqual(Spark, Saved(storage).Position);
            Assert.IsFalse(order.Undo());
            Assert.AreEqual(1, order.BatchIndex);
        }

        [Test]
        public void RestartAsksFirstAndKeepsTheFlasksDone()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Solve(order, BaseSolution);
            order.Next();
            Pour(order, 1, 3);
            int writes = storage.Writes;

            order.AskRestart();
            Assert.AreEqual(OrderScreen.Restart, order.Screen);
            Assert.AreEqual(TapKind.Ignored, order.Tap(0).Kind);
            order.CancelRestart();
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual("AA - B @C =FF !F2", order.Field.Position);
            Assert.AreEqual(writes, storage.Writes);

            order.AskRestart();
            order.ConfirmRestart();
            Assert.AreEqual(Spark, Saved(storage).Position);
            Assert.AreEqual("", Saved(storage).UndoStack);
            Assert.AreEqual("base", Saved(storage).Completed);
        }

        [Test]
        public void RestartFromThePauseLaysTheBrewOutAtOnce()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Solve(order, BaseSolution);
            order.Next();
            Pour(order, 1, 3);

            order.RestartBrew();
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual(Spark, order.Field.Position);
            Assert.AreEqual(Spark, Saved(storage).Position);
            Assert.AreEqual("", Saved(storage).UndoStack);
            Assert.AreEqual("base", Saved(storage).Completed);
        }

        [Test]
        public void TheHintIsAskedOnAStillFieldNotYetDone()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Assert.IsTrue(order.Still);
            Assert.IsTrue(order.CanHint);

            Assert.AreEqual(TapKind.Selected, order.Tap(1).Kind);
            Assert.AreEqual(TapKind.Poured, order.Tap(2).Kind);
            Assert.IsFalse(order.Still);
            Assert.IsFalse(order.CanHint);
            order.PourShown();
            Assert.IsTrue(order.CanHint);

            Solve(order, BaseSolution.Skip(1).ToArray());
            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
            Assert.IsFalse(order.CanHint);
            Assert.AreEqual(HintAnswer.NotNow, order.Hint());
            Assert.AreEqual(PotionOrder.HintBudget, order.HintsLeft);
        }

        [Test]
        public void TheHintShowsOneProvenMoveAndFollowsThePlayersTaps()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            order.Tap(0);
            Assert.AreEqual(HintAnswer.Shown, order.Hint());
            FreeField field = order.Field;
            Assert.AreEqual(FieldNotice.Hint, field.Notice);
            Assert.AreEqual(-1, field.Puzzle.Selected);
            Assert.AreEqual(field.HintMove.From, field.HintVessel);

            Assert.AreEqual("1", Saved(storage).HintsUsed);
            Assert.AreEqual(PotionOrder.HintBudget - 1, order.HintsLeft);
            Move move = field.HintMove;
            Assert.AreEqual(TapKind.Selected, order.Tap(move.From).Kind);
            Assert.AreEqual(FieldNotice.Hint, field.Notice);
            Assert.AreEqual(move.To, field.HintVessel);
            Assert.AreEqual(TapKind.Poured, order.Tap(move.To).Kind);
            Assert.AreEqual(FieldNotice.None, field.Notice);
            order.PourShown();
        }

        [Test]
        public void TheOrderHasThreeHintsAndEachTakesAStarFromItsBrew()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            FreeField field = order.Field;
            for (int i = 0; i < PotionOrder.HintBudget; i++)
            {
                Assert.AreEqual(HintAnswer.Shown, order.Hint());
                Move move = field.HintMove;
                Pour(order, move.From, move.To);
            }

            Assert.AreEqual(0, order.HintsLeft);
            Assert.AreEqual(HintAnswer.NoneLeft, order.Hint());
            Assert.AreEqual(FieldNotice.None, field.Notice);

            var solver = new Solver(field.Puzzle.State, FreeField.HintBudget);
            Assert.AreEqual(SolveStatus.Solved, solver.Run());
            foreach (Move rest in solver.Solution)
            {
                Pour(order, rest.From, rest.To);
            }

            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
            Assert.AreEqual(new[] { 1 }, order.Stars);
            Assert.AreEqual("1", Saved(storage).BatchStars);
            Assert.AreEqual("3", Saved(storage).HintsUsed);

            order.Next();
            Assert.AreEqual("3,0", Saved(storage).HintsUsed);
            Assert.AreEqual(HintAnswer.NoneLeft, order.Hint());
        }

        [TestCase(0, 7, 0, 3)]
        [TestCase(0, 9, 0, 3)]
        [TestCase(0, 10, 0, 2)]
        [TestCase(0, 16, 0, 2)]
        [TestCase(0, 17, 0, 1)]
        [TestCase(0, 7, 1, 2)]
        [TestCase(1, 3, 1, 2)]
        [TestCase(1, 5, 0, 3)]
        [TestCase(1, 6, 0, 2)]
        [TestCase(2, 3, 3, 1)]
        [TestCase(2, 30, 2, 1)]
        public void ABrewsStarsComeFromItsMovesAndHints(int brew, int moves, int hints, int stars)
        {
            Assert.AreEqual(stars, OrderBook.First.Brews[brew].StarsFor(moves, hints));
        }

        [TestCase(9, 3, 3)]
        [TestCase(8, 3, 3)]
        [TestCase(7, 3, 2)]
        [TestCase(5, 3, 2)]
        [TestCase(4, 3, 1)]
        [TestCase(3, 3, 1)]
        [TestCase(2, 1, 2)]
        public void TheOrdersMedallionsComeFromItsBrewsStars(int total, int brews, int medallions)
        {
            Assert.AreEqual(medallions, PotionOrder.RatingOf(total, brews));
        }

        [Test]
        public void AnOrderWithABrewNotRatedHasNoMedallions()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Assert.AreEqual(0, order.OrderStars);
            Solve(order, BaseSolution);
            Assert.AreEqual(3, order.OrderStars);
        }

        [Test]
        public void UndoAndRestartAreFreeForTheStars()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Pour(order, 0, 2);
            Assert.IsTrue(order.Undo());
            Pour(order, 0, 2);
            order.AskRestart();
            order.ConfirmRestart();
            Solve(order, BaseSolution);
            Assert.AreEqual(new[] { 3 }, order.Stars);
            Assert.AreEqual(PotionOrder.MaxStars, order.TotalStars);
            Assert.IsTrue(order.Rated);
        }

        [Test]
        public void AHintSpentStaysSpentAfterANewProcess()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Assert.AreEqual(HintAnswer.Shown, order.Hint());
            PotionOrder again = new PotionCourse(storage, true).Order;
            Assert.AreEqual(OrderScreen.Field, again.Screen);
            Assert.AreEqual(FieldNotice.None, again.Field.Notice);
            Assert.AreEqual(PotionOrder.HintBudget - 1, again.HintsLeft);
            Assert.AreEqual(1, again.HintsHere);
        }

        [Test]
        public void ASaveFromBeforeTheStarsOpensWithItsBrewsNotRated()
        {
            Storage storage = AfterThird();
            storage.Files[PotionOrder.Key] = Save(OrderPhase.Ritual, 2, "", "", "base,spark,binder", "spark");
            PotionOrder order = new PotionCourse(storage, true).Order;
            Assert.AreEqual(OrderScreen.Ritual, order.Screen);
            Assert.AreEqual(new[] { 0, 0, 0 }, order.Stars);
            Assert.IsFalse(order.Rated);
            Assert.AreEqual(PotionOrder.HintBudget, order.HintsLeft);
            Assert.IsTrue(order.PourIn(0));
            Assert.AreEqual(OrderSnapshot.Version, Saved(storage).SchemaVersion);
        }

        [TestCase("3", "0,0")]
        [TestCase("3,3", "0")]
        [TestCase("4,3", "0,0")]
        [TestCase("0,3", "0,0")]
        [TestCase("3,3", "2,2")]
        [TestCase("3,3", "0,-1")]
        public void ASaveWithStarsOrHintsThatDoNotFitIsNoPlaceToGoBackTo(string stars, string hints)
        {
            Storage storage = AfterThird();
            storage.Files[PotionOrder.Key] = new OrderSnapshot(OrderSnapshot.Version, OrderBook.First.OrderId, 1, OrderPhase.BatchResult, 1, OrderBook.First.Brews[1].LayoutHash, "A - B @ =FF+2 !F2", "AA C B @ =FF !F2|AA - B @C =FF !F2|A - B @FF =FF !F2", "base,spark", "", "", stars, hints).ToJson();
            Assert.AreEqual(OrderScreen.LoadFailed, new PotionCourse(storage, true).Order.Screen);
        }

        [Test]
        public void BrewAgainStartsTheOrderAnewAndLeavesTheLessons()
        {
            Storage storage = AfterThird();
            (string, string, string) lessons = (storage.Files[FirstPotion.Key], storage.Files[SecondPotion.Key], storage.Files[ThirdPotion.Key]);
            PotionOrder order = ToRitual(storage).Order;
            for (int i = 0; i < 3; i++)
            {
                order.PourIn(i);
                order.PourInShown();
            }

            order.Seal();
            order.RevealShown();
            order.Replay();
            Assert.AreEqual(OrderScreen.Request, order.Screen);
            OrderSnapshot saved = Saved(storage);
            Assert.AreEqual(OrderPhase.Request, saved.Phase);
            Assert.AreEqual("", saved.Completed);
            Assert.AreEqual("", saved.Poured);
            Assert.AreEqual("", saved.SealReceipt);
            Assert.AreEqual("", saved.BatchStars);
            Assert.AreEqual("", saved.HintsUsed);
            Assert.AreEqual(PotionOrder.HintBudget, order.HintsLeft);
            Assert.AreEqual(lessons, (storage.Files[FirstPotion.Key], storage.Files[SecondPotion.Key], storage.Files[ThirdPotion.Key]));
            order.Accept();
            Assert.AreEqual(Base, order.Field.Position);
        }

        [Test]
        public void AnotherTapPutsTheHintAway()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            order.Hint();
            int other = order.Field.HintMove.From == 0 ? 1 : 0;
            order.Tap(other);
            Assert.AreEqual(FieldNotice.None, order.Field.Notice);
            Assert.AreEqual(-1, order.Field.HintVessel);
        }

        [Test]
        public void TheCauldronsForecastIsTheCoresPourOnACopy()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Assert.AreEqual(-1, order.Field.Mixer);
            order.Tap(0);
            Assert.AreEqual(ForecastKind.None, order.Field.Forecast().Kind);
            order.Tap(0);
            Solve(order, BaseSolution);
            order.Next();
            FreeField field = order.Field;
            Assert.AreEqual(3, field.Mixer);

            order.Tap(1);
            string before = field.Position;
            FieldForecast pour = field.Forecast();
            Assert.AreEqual(ForecastKind.Pour, pour.Kind);
            Assert.AreEqual(PuzzleState.Yellow, pour.Color);
            Assert.AreEqual(1, pour.Portions);
            Assert.AreEqual(before, field.Position);
            Assert.AreEqual(TapKind.Poured, order.Tap(3).Kind);
            order.PourShown();

            order.Tap(0);
            FieldForecast mix = field.Forecast();
            Assert.AreEqual(ForecastKind.Mix, mix.Kind);
            Assert.AreEqual(PuzzleState.Red, mix.Recipe.First);
            Assert.AreEqual(PuzzleState.Yellow, mix.Recipe.Second);
            Assert.AreEqual(PuzzleState.Orange, mix.Color);
            Assert.AreEqual(2, mix.Portions);
            order.Tap(2);
            FieldForecast refused = field.Forecast();
            Assert.AreEqual(ForecastKind.Refused, refused.Kind);
            Assert.AreEqual(3, refused.Target);

            order.Tap(2);
            order.Tap(3);
            Assert.AreEqual(ForecastKind.None, field.Forecast().Kind);
        }

        [Test]
        public void TheRitualTakesEachFlaskOnceInAnyOrderAndTheSealOnce()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToRitual(storage).Order;
            Assert.AreEqual(OrderScreen.Ritual, order.Screen);
            Assert.AreEqual("base,spark,binder", Saved(storage).Completed);
            Assert.AreEqual("", Saved(storage).Poured);
            Assert.IsFalse(order.CanSeal);
            Assert.IsFalse(order.Seal());

            Assert.IsTrue(order.PourIn(1));
            Assert.AreEqual("spark", Saved(storage).Poured);
            Assert.AreEqual(1, order.PendingPour);
            Assert.AreEqual(0, order.PouredShown);
            Assert.IsFalse(order.PourIn(2));
            order.PourInShown();
            Assert.AreEqual(1, order.PouredShown);
            Assert.IsFalse(order.PourIn(1));
            Assert.IsTrue(order.PourIn(2));
            order.PourInShown();
            Assert.IsTrue(order.PourIn(0));
            Assert.IsFalse(order.CanSeal);
            order.PourInShown();
            Assert.AreEqual("spark,binder,base", Saved(storage).Poured);
            Assert.IsTrue(order.CanSeal);

            Assert.IsTrue(order.Seal());
            Assert.IsFalse(order.Seal());
            OrderSnapshot saved = Saved(storage);
            Assert.AreEqual(OrderPhase.Result, saved.Phase);
            Assert.AreEqual(OrderBook.First.ReceiptKey, saved.SealReceipt);
            Assert.IsTrue(order.Revealing);
            Assert.AreEqual(TapKind.Ignored, order.Tap(0).Kind);
            order.Home();
            Assert.AreEqual(OrderScreen.Ritual, order.Screen);
            order.RevealShown();
            Assert.AreEqual(OrderScreen.Result, order.Screen);
            Assert.IsTrue(order.TakeWin());
            Assert.IsFalse(order.TakeWin());

            int writes = storage.Writes;
            order.WatchAgain();
            Assert.IsTrue(order.Revealing);
            Assert.IsTrue(order.Replaying);
            order.RevealShown();
            Assert.AreEqual(OrderScreen.Result, order.Screen);
            Assert.IsFalse(order.TakeWin());
            Assert.AreEqual(writes, storage.Writes);
            Assert.AreEqual(OrderBook.First.ReceiptKey, Saved(storage).SealReceipt);
        }

        [TestCase(OrderPhase.Request, 0, "", "", "", "", OrderScreen.Request)]
        [TestCase(OrderPhase.Field, 0, "BCBB ABC A =CCAA", Base, "", "", OrderScreen.Field)]
        [TestCase(OrderPhase.Field, 1, "AA - B @C =FF !F2", Spark, "base", "", OrderScreen.Field)]
        [TestCase(OrderPhase.BatchResult, 2, "B - A =CB+2", "BCA B - =CB|BC B A =CB|B B A =CB+1", "base,spark,binder", "", OrderScreen.BatchResult)]
        [TestCase(OrderPhase.Ritual, 2, "", "", "base,spark,binder", "binder", OrderScreen.Ritual)]
        [TestCase(OrderPhase.Result, 2, "", "", "base,spark,binder", "binder,base,spark", OrderScreen.Result)]
        public void ANewProcessOpensEachSavedPlace(OrderPhase phase, int index, string position, string undo, string completed, string poured, OrderScreen screen)
        {
            Storage storage = AfterThird();
            storage.Files[PotionOrder.Key] = Save(phase, index, position, undo, completed, poured, phase == OrderPhase.Result ? OrderBook.First.ReceiptKey : "");
            var course = new PotionCourse(storage, true);
            PotionOrder order = course.Order;
            Assert.IsTrue(course.OnOrder);
            Assert.IsFalse(course.OnThird);
            Assert.AreEqual(screen, order.Screen);
            Assert.AreEqual(CauldronScreen.None, course.Third.Screen);
            Assert.IsFalse(order.TakeWin());
            Assert.IsFalse(order.Revealing);
            if (phase == OrderPhase.Field)
            {
                Assert.AreEqual(position, order.Field.Position);
                Assert.AreEqual(-1, order.Field.Puzzle.Selected);
                Assert.IsTrue(order.CanUndo);
                Assert.IsTrue(order.Undo());
                Assert.AreEqual(undo, Saved(storage).Position);
            }

            if (phase == OrderPhase.Ritual)
            {
                Assert.IsTrue(order.ShowsPoured(2));
                Assert.AreEqual(-1, order.PendingPour);
                Assert.AreEqual(1, order.PouredShown);
            }
        }

        [Test]
        public void AFlaskWrittenIntoTheBowlIsThereAfterANewProcessWithoutItsStream()
        {
            Storage storage = AfterThird();
            PotionCourse course = ToRitual(storage);
            course.Order.PourIn(0);
            course.Suspend();
            PotionOrder again = new PotionCourse(storage, true).Order;
            Assert.AreEqual(OrderScreen.Ritual, again.Screen);
            Assert.IsTrue(again.ShowsPoured(0));
            Assert.AreEqual(-1, again.PendingPour);
        }

        [TestCase(OrderPhase.Field, 0, "BCBB ABC A =CCAA", Base, "spark", "")]
        [TestCase(OrderPhase.Field, 1, "AA C B @ =FF !F2", "", "", "")]
        [TestCase(OrderPhase.Field, 0, "BCBB AB A =CCAA+1", Base, "", "")]
        [TestCase(OrderPhase.Field, 2, "B - A =CB+2", "BCA B - =CB|BC B A =CB|B B A =CB+1", "base,spark", "")]
        [TestCase(OrderPhase.BatchResult, 0, "BCBB ABC A =CCAA", Base, "base", "")]
        [TestCase(OrderPhase.Ritual, 2, "", "", "base,spark", "")]
        [TestCase(OrderPhase.Ritual, 2, "", "", "base,spark,binder", "base,base")]
        [TestCase(OrderPhase.Ritual, 2, Binder, "", "base,spark,binder", "")]
        [TestCase(OrderPhase.Result, 2, "", "", "base,spark,binder", "base,spark")]
        [TestCase(OrderPhase.Request, 0, "", "", "base", "")]
        public void ASaveAgainstFlowsInvariantsIsNoPlaceToGoBackTo(OrderPhase phase, int index, string position, string undo, string completed, string poured)
        {
            Storage storage = AfterThird();
            storage.Files[PotionOrder.Key] = Save(phase, index, position, undo, completed, poured, phase == OrderPhase.Result ? OrderBook.First.ReceiptKey : "");
            PotionOrder order = new PotionCourse(storage, true).Order;
            Assert.AreEqual(OrderScreen.LoadFailed, order.Screen);
        }

        [Test]
        public void ASaveOfAnotherOrderOrSchemaIsNoPlaceToGoBackTo()
        {
            foreach (string text in new[]
            {
                new OrderSnapshot(3, OrderBook.First.OrderId, 1, OrderPhase.Request, 0, OrderBook.First.Brews[0].LayoutHash, "", "", "", "", "").ToJson(),
                new OrderSnapshot(1, "OTHER", 1, OrderPhase.Request, 0, OrderBook.First.Brews[0].LayoutHash, "", "", "", "", "").ToJson(),
                new OrderSnapshot(1, OrderBook.First.OrderId, 2, OrderPhase.Request, 0, OrderBook.First.Brews[0].LayoutHash, "", "", "", "", "").ToJson(),
                new OrderSnapshot(1, OrderBook.First.OrderId, 1, OrderPhase.Request, 0, OrderBook.First.Brews[1].LayoutHash, "", "", "", "", "").ToJson(),
                new OrderSnapshot(1, OrderBook.First.OrderId, 1, OrderPhase.Result, 2, OrderBook.First.Brews[2].LayoutHash, "", "", "base,spark,binder", "base,spark,binder", "OTHER/r1").ToJson(),
            })
            {
                Storage storage = AfterThird();
                storage.Files[PotionOrder.Key] = text;
                Assert.AreEqual(OrderScreen.LoadFailed, new PotionCourse(storage, true).Order.Screen);
            }
        }

        [Test]
        public void ADamagedSaveFallsBackToItsBackup()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Pour(order, 1, 2);
            storage.Files[PotionOrder.Key] = "not a save";
            PotionOrder again = new PotionCourse(storage, true).Order;
            Assert.IsTrue(again.UsedBackup);
            Assert.AreEqual("BCBB ABC A =CCAA", again.Field.Position);
        }

        [Test]
        public void WithBothCopiesDamagedE1StartsTheOrderAnewAndKeepsTheLessons()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToField(storage).Order;
            Solve(order, BaseSolution);
            storage.Files[PotionOrder.Key] = "not a save";
            storage.Files[PotionOrder.Key + "-backup"] = "{}";

            var course = new PotionCourse(storage, true);
            Assert.AreEqual(OrderScreen.LoadFailed, course.Order.Screen);
            course.Home();
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(OrderScreen.LoadFailed, course.Order.Screen);

            course.Order.RestartAfterLoadFailure();
            Assert.AreEqual(OrderScreen.Field, course.Order.Screen);
            Assert.AreEqual(0, course.Order.BatchIndex);
            OrderSnapshot saved = Saved(storage);
            Assert.AreEqual(Base, saved.Position);
            Assert.AreEqual("", saved.Completed);
            Assert.AreEqual("not a save", storage.Files[PotionOrder.Key + "-damaged"]);
            Assert.AreEqual("{}", storage.Files[PotionOrder.Key + "-backup-damaged"]);
            Assert.AreEqual(ThirdDone, storage.Files[ThirdPotion.Key]);
        }

        [Test]
        public void AFailedWriteOfAPourWaitsAsE2AndIsWrittenAgainAsItWas()
        {
            Storage storage = AfterThird();
            PotionCourse course = ToField(storage);
            PotionOrder order = course.Order;
            order.Tap(1);
            storage.FailOnce = PotionOrder.Key;
            Assert.AreEqual(TapKind.Poured, order.Tap(2).Kind);
            Assert.IsTrue(order.SaveFailed);
            order.PourShown();
            Assert.AreEqual(Base, Saved(storage).Position);
            Assert.AreEqual(TapKind.Ignored, order.Tap(0).Kind);
            Assert.AreEqual(HintAnswer.NotNow, order.Hint());
            Assert.IsFalse(order.CanHint);
            Assert.IsFalse(order.Undo());
            course.Home();
            Assert.IsTrue(course.OnOrder);
            Assert.IsTrue(order.RetrySave());
            Assert.AreEqual("BCBB ABC A =CCAA", Saved(storage).Position);
        }

        [Test]
        public void AFailedWriteOfAFlaskInTheBowlLeavesItsStreamForTheRetry()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToRitual(storage).Order;
            storage.FailOnce = PotionOrder.Key;
            Assert.IsTrue(order.PourIn(2));
            Assert.IsTrue(order.SaveFailed);
            Assert.AreEqual(2, order.PendingPour);
            Assert.AreEqual(-1, order.PourToDraw);
            Assert.IsFalse(order.PourIn(0));
            Assert.AreEqual("", Saved(storage).Poured);
            Assert.IsTrue(order.RetrySave());
            Assert.AreEqual("binder", Saved(storage).Poured);
            Assert.AreEqual(2, order.PendingPour);
            Assert.AreEqual(2, order.PourToDraw);
            order.PourInShown();
            Assert.AreEqual(-1, order.PourToDraw);
            Assert.IsTrue(order.PourIn(0));
            Assert.AreEqual(0, order.PourToDraw);
        }

        [Test]
        public void AFailedWriteOfTheSealWaitsAndTheRevealComesWithTheRetry()
        {
            Storage storage = AfterThird();
            PotionOrder order = ToRitual(storage).Order;
            for (int i = 0; i < 3; i++)
            {
                order.PourIn(i);
                order.PourInShown();
            }

            storage.FailOnce = PotionOrder.Key;
            Assert.IsTrue(order.Seal());
            Assert.IsTrue(order.SaveFailed);
            Assert.AreEqual("", Saved(storage).SealReceipt);
            Assert.IsFalse(order.RevealReady);
            Assert.IsFalse(order.Seal());
            Assert.IsTrue(order.RetrySave());
            Assert.AreEqual(OrderBook.First.ReceiptKey, Saved(storage).SealReceipt);
            Assert.IsTrue(order.RevealReady);
            order.RevealShown();
            Assert.AreEqual(OrderScreen.Result, order.Screen);
            Assert.IsFalse(order.RevealReady);
        }

        [Test]
        public void WhileAWriteWaitsTheOrderTakesNoStepOn()
        {
            Storage storage = AfterThird();
            var course = new PotionCourse(storage, true);
            PotionOrder order = course.Order;
            storage.FailOnce = PotionOrder.Key;
            course.FirstOrderAfterThird();
            Assert.IsTrue(order.SaveFailed);
            order.Accept();
            Assert.AreEqual(OrderScreen.Request, order.Screen);
            Assert.IsTrue(order.RetrySave());
            order.Accept();
            Assert.AreEqual(OrderScreen.Field, order.Screen);

            Solve(order, BaseSolution[..^1]);
            (int from, int to) = BaseSolution[^1];
            order.Tap(from);
            storage.FailOnce = PotionOrder.Key;
            Assert.AreEqual(TapKind.Poured, order.Tap(to).Kind);
            order.PourShown();
            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
            order.Next();
            Assert.AreEqual(0, order.BatchIndex);
            Assert.AreEqual(OrderPhase.Field, Saved(storage).Phase);
            Assert.IsTrue(order.RetrySave());
            Assert.AreEqual(OrderPhase.BatchResult, Saved(storage).Phase);
            order.Next();
            Assert.AreEqual(1, order.BatchIndex);
            Assert.AreEqual(OrderScreen.Field, order.Screen);
        }

        [Test]
        public void HomeKeepsEachPlaceAndContinueReturnsToIt()
        {
            Storage storage = AfterThird();
            PotionCourse course = ToField(storage);
            PotionOrder order = course.Order;
            Pour(order, 1, 2);
            order.Tap(0);
            course.Home();
            Assert.IsFalse(course.OnOrder);
            course.Begin();
            Assert.AreEqual(OrderScreen.Field, order.Screen);
            Assert.AreEqual(-1, order.Field.Puzzle.Selected);
            Assert.AreEqual("BCBB ABC A =CCAA", order.Field.Position);
            Assert.IsTrue(order.CanUndo);

            Solve(order, new[] { (1, 3), (0, 1), (0, 3), (1, 0), (1, 2), (2, 3) });
            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
            course.Home();
            course.Begin();
            Assert.AreEqual(OrderScreen.BatchResult, order.Screen);
        }

        [Test]
        public void TheWholeOrderLeavesTheLessonsSavesAsTheyWere()
        {
            Storage storage = AfterThird();
            PotionCourse course = ToRitual(storage);
            for (int i = 0; i < 3; i++)
            {
                course.Order.PourIn(i);
                course.Order.PourInShown();
            }

            course.Order.Seal();
            course.Order.RevealShown();
            course.Suspend();
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(ThirdDone, storage.Files[ThirdPotion.Key]);
            course.Home();
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(OrderScreen.Result, course.Order.Screen);
            Assert.IsFalse(course.Order.TakeWin());
        }

        [Test]
        public void TheSnapshotHasFlowsFields()
        {
            Storage storage = AfterThird();
            ToField(storage);
            Dictionary<string, object> fields = FlatJson.Read(storage.Files[PotionOrder.Key]);
            Assert.AreEqual(
                new[] { "schema_version", "order_id", "order_revision", "phase", "batch_index", "batch_layout_hash", "position_encoded", "undo_stack", "completed_batch_ids", "poured_ids", "seal_receipt", "batch_stars", "hints_used" }.OrderBy(k => k),
                fields.Keys.OrderBy(k => k));
            Assert.AreEqual(storage.Files[PotionOrder.Key], storage.Files[PotionOrder.Key + "-backup"]);
        }

        [TestCase(360f, 753f, 0, 39f, 0, 26.892f, 441.424f, 60.216f, 129.114f, 18.5f, 430.886f, 77f, 143.114f)]
        [TestCase(360f, 753f, 1, 26.512f, 3, 219.3f, 531.691f, 52.6f, 37.073f, 215.3f, 522f, 60.6f, 52f)]
        [TestCase(360f, 753f, 2, 39f, 3, 271.332f, 489.813f, 63.336f, 80.725f, 264.5f, 479.275f, 77f, 94.725f)]
        [TestCase(320f, 640f, 0, 32f, 0, 27.296f, 350.604f, 49.408f, 105.94f, 18.5f, 341.06f, 67f, 119.94f)]
        [TestCase(320f, 640f, 1, 22.48f, 3, 195.3f, 423.757f, 44.6f, 31.435f, 191.3f, 409f, 52.6f, 52f)]
        public void TheFieldsAreLaidOutAsThePackages(float width, float height, int batch, float scale, int vessel, float x, float y, float w, float h, float hx, float hy, float hw, float hh)
        {
            PuzzleState state = new FreeField(OrderBook.First.LevelOf(batch)).Puzzle.State;
            var shapes = new List<LiquidShape>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                Vessel kind = state.IsMixer(b) ? Vessel.Cauldron : state.IsVial(b) ? Vessel.Vial : b % 2 == 1 ? Vessel.Pear : Vessel.Flask;
                shapes.Add(new LiquidShape(state.Capacity(b), kind));
            }

            var layout = PotionLayout.Of(shapes, width, height, PotionLayoutSpec.Order);
            const float near = 0.01f;
            Assert.AreEqual(height - 188f, layout.Base, near);
            Assert.AreEqual(scale, layout.Scale, near);
            Assert.AreEqual(x, layout.Vessels[vessel].X, near);
            Assert.AreEqual(y, layout.Vessels[vessel].Y, near);
            Assert.AreEqual(w, layout.Vessels[vessel].Width, near);
            Assert.AreEqual(h, layout.Vessels[vessel].Height, near);
            Assert.AreEqual(hx, layout.Hits[vessel].X, near);
            Assert.AreEqual(hy, layout.Hits[vessel].Y, near);
            Assert.AreEqual(hw, layout.Hits[vessel].Width, near);
            Assert.AreEqual(hh, layout.Hits[vessel].Height, near);
        }
    }
}
