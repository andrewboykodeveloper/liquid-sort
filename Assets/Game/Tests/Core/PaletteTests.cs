using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class PaletteTests
    {
        private static PuzzleState S(string layout, int capacity = 4) => PuzzleState.Decode(layout, capacity);
        [TestCase(PuzzleState.Red, PuzzleState.Yellow, PuzzleState.Orange)]
        [TestCase(PuzzleState.Yellow, PuzzleState.Blue, PuzzleState.Green)]
        [TestCase(PuzzleState.Blue, PuzzleState.Red, PuzzleState.Purple)]
        public void TwoPrimariesMakeTheirMix(int a, int b, int mix)
        {
            Assert.AreEqual(mix, PuzzleState.Mix(a, b));
            Assert.AreEqual(mix, PuzzleState.Mix(b, a));
        }

        [Test]
        public void NothingElseMixes()
        {
            Assert.AreEqual(-1, PuzzleState.Mix(PuzzleState.Red, PuzzleState.Red));
            Assert.AreEqual(-1, PuzzleState.Mix(PuzzleState.Green, PuzzleState.Red));
            Assert.AreEqual(-1, PuzzleState.Mix(PuzzleState.Green, PuzzleState.Orange));
            Assert.AreEqual(-1, PuzzleState.Mix(7, PuzzleState.Blue));
        }

        [Test]
        public void APrimaryPouredOntoAnotherInAMixerBecomesTwoOfTheMix()
        {
            PuzzleState state = S("CB - @");
            Assert.IsTrue(state.Pour(0, 2).Accepted);
            Assert.AreEqual("C - @B", state.Encode(4));
            PourResult mixed = state.Pour(0, 2);
            Assert.IsTrue(mixed.Accepted);
            Assert.AreEqual(1, mixed.Quantity);
            Assert.AreEqual(PuzzleState.Green, mixed.MixedColor);
            Assert.AreEqual("- - @DD", state.Encode(4));
            Assert.AreEqual(2, state.ColorCounts()[PuzzleState.Green]);
            Assert.AreEqual(0, state.ColorCounts()[PuzzleState.Yellow] + state.ColorCounts()[PuzzleState.Blue]);
        }

        [Test]
        public void AMixerTakesOnlyOnePortionToMix()
        {
            PuzzleState state = S("CCC @B");
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(1, result.Quantity);
            Assert.AreEqual("CC @DD", state.Encode(4));
        }

        [Test]
        public void AMixDoesNotMixAgainNorTakeAnotherColor()
        {
            Assert.AreEqual(Refusal.MixerOnlyPrimaries, S("A @D").Pour(0, 1).Refusal);
            Assert.AreEqual(Refusal.MixerOnlyPrimaries, S("D @A").Pour(0, 1).Refusal);
            Assert.AreEqual(Refusal.ColorMismatch, S("D BA").Pour(0, 1).Refusal);
            Assert.AreEqual(Refusal.TargetFull, S("C @AA").Pour(0, 1).Refusal);
        }

        [Test]
        public void TheSameColorInAMixerJustSits()
        {
            PuzzleState state = S("AA @");
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(2, result.Quantity);
            Assert.AreEqual(-1, result.MixedColor);
            Assert.AreEqual("- @AA", state.Encode(4));
        }

        [Test]
        public void AMixerIsNeverCorkedAndMustBeEmptyToWin()
        {
            PuzzleState full = S("AAAA @DD");
            Assert.IsFalse(full.IsComplete(1));
            Assert.IsFalse(full.IsWon);
            Assert.IsTrue(S("AAAA DDDD @").IsWon);
            Assert.AreEqual(Refusal.None, full.SourceRefusal(1));
        }

        [Test]
        public void TheTextFormKeepsMixers()
        {
            foreach (string text in new[] { "@", "@C", "AB @DD -", "@A:3 BB", "BCBC - @ !D4", "AB @ !D4F8" })
            {
                Assert.AreEqual(text, PuzzleState.Decode(text, 4).Encode(4));
            }

            Assert.IsTrue(S("A @").IsMixer(1));
            Assert.AreEqual(2, S("A @").Capacity(1));
            Assert.IsFalse(S("A -").IsMixer(1));
        }

        [Test]
        public void AMixerIsNotInterchangeableWithABottle()
        {
            ulong[] scratch = new ulong[3];
            Assert.AreNotEqual(S("A @ -:2").CanonicalKey(scratch), S("A -:2 -:2").CanonicalKey(scratch));
            Assert.AreEqual(S("A @ -:2").CanonicalKey(scratch), S("A -:2 @").CanonicalKey(scratch));
        }

        [Test]
        public void TheLessonIsSolvedBySixPoursThroughTheMixer()
        {
            PuzzleState state = S("BCBC - - @");
            foreach ((int from, int to) in new[] { (0, 3), (0, 3), (3, 1), (0, 3), (0, 3), (3, 1) })
            {
                Assert.IsTrue(state.Pour(from, to).Accepted, $"{from}>{to}");
            }

            Assert.IsTrue(state.IsWon);
            Assert.AreEqual("- DDDD - @", state.Encode(4));
        }

        [Test]
        public void AMixerMakesOnlyWhatTheLevelAsksFor()
        {
            PuzzleState state = S("ACBA ACBA - @ !D4");
            Assert.IsTrue(state.Pour(0, 3).Accepted);
            PourResult refused = state.Pour(0, 3);
            Assert.AreEqual(Refusal.MixNotNeeded, refused.Refusal);
            Assert.AreEqual("ACB ACBA - @A !D4", state.Encode(4));
        }

        [Test]
        public void AMixerMakesNoMoreThanTheLevelAsksFor()
        {
            PuzzleState state = S("DDDD CB CBC - @C !D4");
            Assert.AreEqual(Refusal.MixNotNeeded, state.Pour(1, 4).Refusal);
            Assert.AreEqual(4, state.CountOf(PuzzleState.Green));
            Assert.IsTrue(S("DD CB - @C !D4").CanPour(1, 3));
        }

        [Test]
        public void ALevelsGoalsLimitItsMixer()
        {
            var level = new LevelInfo(1, "P", 1, 1, LevelLabel.Normal, 4, TipKind.None, new List<Move>(), "BCBC - - @", GameMode.Orders, new[] { new Goal(PuzzleState.Green, 4) });
            PuzzleState state = level.CreateState();
            Assert.IsTrue(state.MixesLimited);
            Assert.AreEqual(4, state.MixBudget(PuzzleState.Green));
            Assert.AreEqual(0, state.MixBudget(PuzzleState.Orange));
            Assert.AreEqual("BCBC - - @ !D4", state.Encode(4));
        }

        [Test]
        public void UsingUpOneIngredientTooSoonIsADeadEndTheSolverProves()
        {
            PuzzleState state = S("BABA CCBB - - @ !D4E4");
            Assert.AreEqual(SolveStatus.Solved, Solver.Solve(state, 200000));
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(S("BABA CCBB - @ !D4E4"), 200000));
            PuzzleState stuck = S("AA CC - - DDDD @ !D4E4");
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(stuck, 200000));
        }

        [Test]
        public void APaletteLevelHasTheIngredientsOfItsGoalsAndIsSolved()
        {
            for (ulong seed = 1; seed <= 8; seed++)
            {
                var spec = new PaletteSpec { Keep = new[] { PuzzleState.Red }, Make = new[] { PuzzleState.Green, seed % 2 == 0 ? PuzzleState.Purple : PuzzleState.Orange } };
                GeneratedLevel made = LevelGenerator.GeneratePalette(spec, seed, 200000);
                PuzzleState state = made.State;
                int[] counts = state.ColorCounts();
                Assert.AreEqual(0, counts[PuzzleState.Green] + counts[PuzzleState.Purple] + counts[PuzzleState.Orange]);
                Assert.AreEqual(4 * (spec.Keep.Length + spec.Make.Length), counts[PuzzleState.Red] + counts[PuzzleState.Blue] + counts[PuzzleState.Yellow]);
                Assert.IsTrue(state.IsMixer(state.BottleCount - 1));
                Assert.AreEqual(1, Enumerable.Range(0, state.BottleCount).Count(state.IsMixer));
                var solver = new Solver(state, 200000);
                Assert.AreEqual(SolveStatus.Solved, solver.Run());
                PuzzleState end = state.Clone();
                foreach (Move move in solver.Solution)
                {
                    end.Pour(move.From, move.To);
                }

                foreach (Goal goal in spec.Goals)
                {
                    Assert.AreEqual(goal.Count, end.ColorCounts()[goal.Color]);
                }
            }
        }

        [Test]
        public void TheOrdersChainHasItsOwnProgressAndSave()
        {
            const string orders = LevelBook.OrdersHeader + "\n" +
                "O01,1,1,normal,4,vial,,1.00,CCAA - =CCAA,visitor_shepherd,order_warm_request,potion_warm,order_warm_thanks\n" +
                "O02,1,2,normal,4,cauldron,,1.00,BA AA - @ =AAEE,visitor_baker,order_love_request,potion_love,order_love_thanks\n";
            var storage = new FakeSaveStorage();
            var model = new GameModel(new GameRules(), new LevelBook(GameModelTestsBook.Main), storage, new LevelBook(orders, GameMode.Orders));
            model.Play(GameMode.Orders);
            Assert.AreEqual("O01", model.Level.Id);
            Assert.AreEqual(GameMode.Orders, model.Level.Mode);
            Assert.AreEqual("potion_warm", model.Level.Visit!.Potion);
            foreach ((int from, int to) in new[] { (0, 1), (0, 2), (1, 2) })
            {
                model.Tap(from);
                model.Tap(to);
            }

            Assert.AreEqual(GamePhase.Won, model.Phase);
            Assert.AreEqual(2, model.OrdersNumber);
            Assert.AreEqual(1, model.LevelNumber);
            model.Next();
            Assert.AreEqual("O02", model.Level.Id);
            model.Tap(1);
            model.Tap(4);

            var again = new GameModel(new GameRules(), new LevelBook(GameModelTestsBook.Main), storage, new LevelBook(orders, GameMode.Orders));
            Assert.AreEqual(2, again.OrdersNumber);
            again.Play(GameMode.Orders);
            Assert.AreEqual("O02", again.Level.Id);
            Assert.AreEqual(1, again.Puzzle.Moves);
            Assert.AreEqual("BA - - @ =AAEE+2", again.Puzzle.State.Encode(4));
            again.Home();
            again.Play(GameMode.Main);
            Assert.AreEqual("L01", again.Level.Id);
        }

        [Test]
        public void ShuffleIsNotForPaletteLevels()
        {
            LevelInfo level = PuzzleTests.Level("BCBC - - @");
            Assert.IsFalse(new Puzzle(level, level.CreateState()).ShuffleAllowed);
        }

        [Test]
        public void AnOrderPastTheBookIsMadeTheSameEveryTime()
        {
            LevelInfo a = new GameModel(new GameRules(), new LevelBook(GameModelTestsBook.Main), new FakeSaveStorage()).OrderAt(3);
            LevelInfo b = new GameModel(new GameRules(), new LevelBook(GameModelTestsBook.Main), new FakeSaveStorage()).OrderAt(3);
            Assert.AreEqual(a.Layout, b.Layout);
            Assert.AreEqual(GameMode.Orders, a.Mode);
            Assert.IsNotNull(a.Visit);
            Assert.IsTrue(a.CreateState().HasVials);
            Assert.AreEqual(SolveStatus.Solved, Solver.Solve(a.CreateState(), 400000));
        }
    }

    internal static class GameModelTestsBook
    {
        public const string Main = LevelBook.Header + "\n" + "L01,1,1,normal,2,pour,0>1,1.00,A A\n";
    }
}
