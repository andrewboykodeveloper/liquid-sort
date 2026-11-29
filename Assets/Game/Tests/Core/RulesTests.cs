using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;

namespace LiquidSort.Core.Tests
{
    public class RulesTests
    {
        private static PuzzleState S(string layout, int capacity = 4) => PuzzleState.Decode(layout, capacity);

        [Test]
        public void TheWorkedExampleWinsInExactlyItsThreeMoves()
        {
            PuzzleState state = S("BA AB -", 2);
            PourResult first = state.Pour(0, 2);
            Assert.AreEqual("B AB A", state.Encode(2));
            Assert.AreEqual((0, 1), (first.Color, first.Quantity));
            Assert.IsFalse(first.Won);

            PourResult second = state.Pour(1, 0);
            Assert.AreEqual("BB A A", state.Encode(2));
            Assert.IsTrue(second.Completed);
            Assert.IsFalse(second.Won);

            PourResult third = state.Pour(1, 2);
            Assert.AreEqual("BB - AA", state.Encode(2));
            Assert.IsTrue(third.Completed);
            Assert.IsTrue(third.Won);
        }

        [Test]
        public void AnEmptySourceIsRefusedAndChangesNothing()
        {
            PuzzleState state = S("- AB");
            PuzzleState before = state.Clone();
            Assert.AreEqual(Refusal.EmptySource, state.Pour(0, 1).Refusal);
            Assert.AreEqual(before, state);
        }

        [Test]
        public void ABottleNeverPoursIntoItself()
        {
            PuzzleState state = S("AB -");
            Assert.AreEqual(Refusal.SameBottle, state.Pour(0, 0).Refusal);
            Assert.AreEqual("AB -", state.Encode(4));
        }

        [Test]
        public void DifferentTopsDoNotMix()
        {
            PuzzleState state = S("BA AB");
            Assert.AreEqual(Refusal.ColorMismatch, state.Pour(0, 1).Refusal);
            Assert.AreEqual("BA AB", state.Encode(4));
        }

        [Test]
        public void AFullTargetTakesNothing()
        {
            PuzzleState state = S("BA ABAB");
            Assert.AreEqual(Refusal.TargetFull, state.Pour(0, 1).Refusal);
            Assert.AreEqual("BA ABAB", state.Encode(4));
        }

        [Test]
        public void ABlockLongerThanTheRoomPoursOnlyWhatFits()
        {
            PuzzleState state = S("BAAA BBA");
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(1, result.Quantity);
            Assert.AreEqual("BAA BBAA", state.Encode(4));
        }

        [Test]
        public void TheWholeTopBlockMovesWhenItFits()
        {
            PuzzleState state = S("BAA -");
            Assert.AreEqual(2, state.Pour(0, 1).Quantity);
            Assert.AreEqual("B AA", state.Encode(4));
        }

        [Test]
        public void OneColorBottlesThatAreNotFullAreNotAWin()
        {
            PuzzleState state = S("AA AA BB BB");
            Assert.IsFalse(state.IsWon);
            PourResult result = state.Pour(0, 1);
            Assert.IsTrue(result.Completed);
            Assert.IsFalse(result.Won);
            Assert.IsTrue(state.Pour(2, 3).Won);
        }

        [Test]
        public void ACorkedBottleNeitherGivesNorTakes()
        {
            PuzzleState state = S("AAAA - BBB");
            Assert.IsTrue(state.IsComplete(0));
            Assert.AreEqual(Refusal.SourceComplete, state.Pour(0, 1).Refusal);
            Assert.AreEqual(Refusal.TargetFull, state.Pour(2, 0).Refusal);
        }

        [Test]
        public void PouringBackAndForthNeverMakesOrLosesLiquid()
        {
            PuzzleState state = S("AA BB -");
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(2, state.Pour(0, 2).Quantity);
                Assert.AreEqual(2, state.Pour(2, 0).Quantity);
            }

            Assert.AreEqual("AA BB -", state.Encode(4));
        }

        [Test]
        public void RandomPoursKeepEveryInvariant()
        {
            var random = new Pcg32(42);
            for (int game = 0; game < 50; game++)
            {
                PuzzleState state = LevelGenerator.Generate(new LevelSpec { Colors = 5, Hidden = game % 6, Lids = game % 3 == 0 ? 1 : 0 }, (ulong)game, 50000).State;
                int[] counts = state.ColorCounts();
                for (int step = 0; step < 60; step++)
                {
                    int a = random.Range(0, state.BottleCount);
                    int b = random.Range(0, state.BottleCount);
                    PuzzleState before = state.Clone();
                    PourResult result = state.Pour(a, b);
                    Assert.AreEqual(counts, state.ColorCounts());
                    for (int k = 0; k < state.BottleCount; k++)
                    {
                        Assert.That(state.Size(k), Is.InRange(0, state.Capacity(k)));
                        if (k != a && k != b && before.LidOpen(k) == state.LidOpen(k))
                        {
                            Assert.AreEqual(before.Encode(4).Split(' ')[k], state.Encode(4).Split(' ')[k]);
                        }
                    }

                    if (!result.Accepted)
                    {
                        Assert.AreEqual(before, state);
                    }
                }
            }
        }

        [Test]
        public void AHiddenLayerShowsItsColorWhenItReachesTheTop()
        {
            PuzzleState state = S("aB -");
            Assert.IsTrue(state.HiddenAt(0, 0));
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(0, result.RevealedBottle);
            Assert.AreEqual(0, result.RevealedColor);
            Assert.IsFalse(state.HiddenAt(0, 0));
            Assert.AreEqual("A B", state.Encode(4));
        }

        [Test]
        public void TheTopBlockStopsAtAHiddenLayer()
        {
            PuzzleState state = S("aA -");
            Assert.AreEqual(1, state.TopRun(0));
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(1, result.Quantity);
            Assert.AreEqual("A A", state.Encode(4));
        }

        [Test]
        public void AHiddenColorIsFixedFromTheStart()
        {
            PuzzleState state = S("bA - BBB");
            state.Pour(0, 1);
            Assert.AreEqual(1, state.ColorAt(0, 0));
            Assert.AreEqual("B A BBB", state.Encode(4));
        }

        [Test]
        public void ABottleCorkedFullShowsWhatWasHiddenInIt()
        {
            PuzzleState state = S("aAA A");
            PourResult result = state.Pour(1, 0);
            Assert.IsTrue(result.Completed);
            Assert.AreEqual("AAAA -", state.Encode(4));
        }

        [Test]
        public void AClosedBottleNeitherGivesNorTakesUntilItsColorIsCorked()
        {
            PuzzleState state = S("A AAA B#A BBB -");
            Assert.IsTrue(state.IsClosed(2));
            Assert.AreEqual(Refusal.SourceClosed, state.Pour(2, 4).Refusal);
            Assert.AreEqual(Refusal.TargetClosed, state.Pour(3, 2).Refusal);

            PourResult result = state.Pour(0, 1);
            Assert.IsTrue(result.Completed);
            Assert.AreEqual(1L << 2, result.OpenedLids);
            Assert.IsFalse(state.IsClosed(2));
            Assert.AreEqual("- AAAA B#a BBB -", state.Encode(4));

            PourResult next = state.Pour(2, 3);
            Assert.IsTrue(next.Accepted);
            Assert.AreEqual(0L, next.OpenedLids);
            Assert.IsTrue(next.Won);
        }

        [Test]
        public void AnOpenLidStaysOpenAndOpensNothingTwice()
        {
            PuzzleState state = S("A AAA BB#A BB");
            state.Pour(0, 1);
            Assert.AreEqual(0L, state.Pour(2, 3).OpenedLids);
            Assert.IsTrue(state.IsWon);
        }

        [Test]
        public void TheTextFormRoundTrips()
        {
            foreach (string text in new[] { "BA AB -", "aB - B#A:2", "abcD AAAA - -#c" })
            {
                Assert.AreEqual(text, PuzzleState.Decode(text, 4).Encode(4));
            }
        }

        [Test]
        public void NoPourLeftIsSeen()
        {
            Assert.IsFalse(S("ABAB BABA").HasAnyMove());
            Assert.IsTrue(S("ABAB BAB").HasAnyMove());
            Assert.IsFalse(S("AAAA BBBB").HasAnyMove());
        }

        [Test]
        public void AnExtraBottleIsEmptyAndOfTheGivenSize()
        {
            PuzzleState state = S("AB BA");
            PuzzleState more = state.WithEmptyBottle(4);
            Assert.AreEqual(3, more.BottleCount);
            Assert.IsTrue(more.IsEmpty(2));
            Assert.AreEqual(4, more.Capacity(2));
            Assert.AreEqual("AB BA", state.Encode(4));
        }
    }
}
