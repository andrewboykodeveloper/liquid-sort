using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;

namespace LiquidSort.Core.Tests
{
    public class PuzzleTests
    {
        public static LevelInfo Level(string layout, int capacity = 4, string hint = "", int number = 1) =>
            new(number, "T" + number, 1, 11, LevelLabel.Normal, capacity, TipKind.None, LevelInfo.ParseMoves(hint), layout);

        private static Puzzle P(string layout, int capacity = 4, string hint = "")
        {
            LevelInfo level = Level(layout, capacity, hint);
            return new Puzzle(level, level.CreateState());
        }

        [Test]
        public void TapThenTapPours()
        {
            Puzzle p = P("BA AB -", 2);
            Assert.AreEqual(TapKind.Selected, p.Tap(0).Kind);
            Assert.AreEqual(0, p.Selected);
            TapOutcome poured = p.Tap(2);
            Assert.AreEqual(TapKind.Poured, poured.Kind);
            Assert.AreEqual(1, poured.Pour.Quantity);
            Assert.AreEqual(-1, p.Selected);
            Assert.AreEqual(1, p.Moves);
        }

        [Test]
        public void TappingTheSelectedBottleOrTheBackgroundPutsItDown()
        {
            Puzzle p = P("BA AB -", 2);
            p.Tap(0);
            Assert.AreEqual(TapKind.Deselected, p.Tap(0).Kind);
            Assert.AreEqual(-1, p.Selected);
            p.Tap(1);
            Assert.AreEqual(TapKind.Deselected, p.Deselect().Kind);
            Assert.AreEqual(TapKind.Ignored, p.Deselect().Kind);
        }

        [Test]
        public void AnEmptyBottleCannotBeLifted()
        {
            Puzzle p = P("BA AB -", 2);
            TapOutcome outcome = p.Tap(2);
            Assert.AreEqual(TapKind.Refused, outcome.Kind);
            Assert.AreEqual(Refusal.EmptySource, outcome.Refusal);
            Assert.AreEqual(-1, p.Selected);
        }

        [Test]
        public void ABottleThatCannotTakeThePourTakesTheSelectionAndSaysWhy()
        {
            Puzzle p = P("BA AB -", 2);
            p.Tap(0);
            TapOutcome outcome = p.Tap(1);
            Assert.AreEqual(TapKind.Reselected, outcome.Kind);
            Assert.AreEqual(Refusal.TargetFull, outcome.Refusal);
            Assert.AreEqual(1, p.Selected);
            Assert.AreEqual(0, p.Moves);
        }

        [Test]
        public void AClosedBottleRefusesAndKeepsTheSelection()
        {
            Puzzle p = P("AB BA#C - CCCC");
            p.Tap(0);
            TapOutcome outcome = p.Tap(1);
            Assert.AreEqual(TapKind.Refused, outcome.Kind);
            Assert.AreEqual(Refusal.TargetClosed, outcome.Refusal);
            Assert.AreEqual(0, p.Selected);
        }

        [Test]
        public void UndoBringsBackEverythingAndNeedsAHistory()
        {
            Puzzle p = P("aB A#B BBB -");
            Assert.IsFalse(p.Undo());
            PuzzleState before = p.State.Clone();
            p.Tap(0);
            p.Tap(2);
            Assert.IsTrue(p.State.IsComplete(2));
            Assert.IsFalse(p.State.IsClosed(1));
            Assert.IsFalse(p.State.HiddenAt(0, 0));
            Assert.IsTrue(p.Undo());
            Assert.AreEqual(before, p.State);
            Assert.IsTrue(p.State.IsClosed(1));
            Assert.IsTrue(p.State.HiddenAt(0, 0));
            Assert.IsFalse(p.CanUndo);
        }

        [Test]
        public void AnAddedBottleStaysThroughUndoAndIsAddedOnce()
        {
            Puzzle p = P("AB BA");
            p.Tap(0);
            Assert.AreEqual(TapKind.Reselected, p.Tap(1).Kind);
            Assert.IsTrue(p.AddBottle(4));
            Assert.IsFalse(p.AddBottle(4));
            Assert.AreEqual(3, p.State.BottleCount);
            p.Tap(0);
            p.Tap(2);
            Assert.IsTrue(p.Undo());
            Assert.AreEqual(3, p.State.BottleCount);
            Assert.IsTrue(p.State.IsEmpty(2));
            Assert.AreEqual(2, p.Start.BottleCount);
        }

        [Test]
        public void ShuffleIsRefusedOnLevelsWithHiddenLayersOrLids()
        {
            Assert.IsFalse(P("aBC CBA ACB - -").ShuffleAllowed);
            Assert.IsFalse(P("ABC#B CBA ACB - -").ShuffleAllowed);
            Assert.IsTrue(P("ABC CBA ACB - -").ShuffleAllowed);
        }

        [Test]
        public void ShuffleDealsAgainAndStartsANewHistory()
        {
            LevelInfo level = Level(LevelGenerator.Generate(new LevelSpec { Colors = 5 }, 8, 100000).State.Encode(4));
            var p = new Puzzle(level, level.CreateState());
            Move first = Solver.OrderedMoves(p.State)[0];
            p.Tap(first.From);
            p.Tap(first.To);
            PuzzleState before = p.State.Clone();
            Assert.IsTrue(p.Shuffle(new Pcg32(3), 50000, 10));
            Assert.AreNotEqual(before, p.State);
            Assert.AreEqual(before.ColorCounts(), p.State.ColorCounts());
            Assert.IsFalse(p.CanUndo);
        }

        [Test]
        public void TheLessonPointerFollowsTheHintAndStopsOnAnotherMove()
        {
            Puzzle p = P("BA AB -", 2, "0>2 1>0 1>2");
            Assert.AreEqual(0, p.HintBottle);
            p.Tap(0);
            Assert.AreEqual(2, p.HintBottle);
            p.Tap(2);
            Assert.AreEqual(1, p.HintBottle);
            p.Tap(1);
            Assert.AreEqual(0, p.HintBottle);
            p.Tap(0);
            Assert.AreEqual(1, p.HintBottle);
            p.Tap(1);
            p.Tap(2);
            Assert.IsTrue(p.State.IsWon);
            Assert.AreEqual(-1, p.HintBottle);

            Puzzle q = P("BA AB -", 2, "0>2 1>0 1>2");
            q.Tap(1);
            q.Tap(2);
            Assert.AreEqual(-1, q.HintBottle);
        }
    }
}
