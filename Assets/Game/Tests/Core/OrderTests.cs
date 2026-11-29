using System;
using LiquidSort.Core;
using NUnit.Framework;

namespace LiquidSort.Core.Tests
{
    public class OrderTests
    {
        private static PuzzleState S(string layout, int capacity = 4) => PuzzleState.Decode(layout, capacity);

        [Test]
        public void AVialTakesItsRecipeInOrder()
        {
            PuzzleState state = S("CCAA - =CCAA");
            Assert.AreEqual(Refusal.VialWrongColor, state.Pour(0, 2).Refusal);
            Assert.AreEqual(2, state.Pour(0, 1).Quantity);
            PourResult yellow = state.Pour(0, 2);
            Assert.IsTrue(yellow.Accepted);
            Assert.AreEqual(2, yellow.Quantity);
            Assert.IsFalse(yellow.Completed);
            PourResult red = state.Pour(1, 2);
            Assert.AreEqual(2, red.Quantity);
            Assert.IsTrue(red.Completed);
            Assert.IsTrue(red.Won);
            Assert.AreEqual("- - =CCAA+4", state.Encode(4));
        }

        [Test]
        public void AVialTakesNoMoreOfAColorThanItsLayerNeeds()
        {
            PuzzleState state = S("BAAA =AAB");
            PourResult result = state.Pour(0, 1);
            Assert.AreEqual(2, result.Quantity);
            Assert.AreEqual("BA =AAB+2", state.Encode(4));
            Assert.AreEqual(Refusal.VialWrongColor, state.Pour(0, 1).Refusal);
        }

        [Test]
        public void WhatIsInAVialStaysThere()
        {
            PuzzleState state = S("AA - =AACC+2");
            Assert.AreEqual(Refusal.SourceVial, state.Pour(2, 1).Refusal);
            Assert.AreEqual(Refusal.SourceVial, state.SourceRefusal(2));
            Assert.AreEqual(Refusal.EmptySource, S("A =AA").SourceRefusal(1));
        }

        [Test]
        public void ALevelWithVialsIsWonWhenTheyAreFullWhateverTheShelf()
        {
            PuzzleState state = S("BCBC BCAA =AA");
            Assert.IsFalse(state.IsWon);
            Assert.IsTrue(state.Pour(1, 2).Won);
            Assert.IsFalse(S("BCBC =AA =BB+2").IsWon);
            Assert.IsTrue(S("BCBC =AA+2 =BB+2").IsWon);
        }

        [Test]
        public void TheCauldronFeedsAVial()
        {
            PuzzleState state = S("BA AA - @ =AAEE");
            Assert.IsTrue(state.Pour(1, 4).Accepted);
            Assert.IsTrue(state.Pour(0, 3).Accepted);
            Assert.IsTrue(state.Pour(0, 3).Accepted);
            Assert.AreEqual("- - - @EE =AAEE+2", state.Encode(4));
            PourResult last = state.Pour(3, 4);
            Assert.AreEqual(2, last.Quantity);
            Assert.IsTrue(last.Won);
        }

        [Test]
        public void TheTextFormKeepsVials()
        {
            foreach (string text in new[] { "=AACC", "=AACC+2", "BA - @ =AAEE+1 =BBBB" })
            {
                Assert.AreEqual(text, PuzzleState.Decode(text, 4).Encode(4));
            }

            PuzzleState state = S("A =AACC+1");
            Assert.IsTrue(state.IsVial(1));
            Assert.AreEqual(4, state.Capacity(1));
            Assert.AreEqual(2, state.RecipeAt(1, 2));
            Assert.AreEqual(1, state.LayerLeft(1));
            Assert.Throws<FormatException>(() => PuzzleState.Decode("=AA+3", 4));
        }

        [Test]
        public void VialsAreNeverInterchangeable()
        {
            ulong[] scratch = new ulong[3];
            Assert.AreNotEqual(S("A =AA =BB").CanonicalKey(scratch), S("A =BB =AA").CanonicalKey(scratch));
            Assert.AreNotEqual(S("AA =AA -:2").CanonicalKey(scratch), S("AA -:2 =AA").CanonicalKey(scratch));
        }

        [Test]
        public void TheSolverSolvesAnOrderAndProvesADeadOne()
        {
            PuzzleState order = S("BCAB ACBA CAB - @ =AAEE");
            var solver = new Solver(order, 200000);
            Assert.AreEqual(SolveStatus.Solved, solver.Run());
            PuzzleState end = order.Clone();
            foreach (Move move in solver.Solution)
            {
                Assert.IsTrue(end.Pour(move.From, move.To).Accepted);
            }

            Assert.IsTrue(end.IsWon);
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(S("CCCC - =AA"), 10000));
        }

        [Test]
        public void AnOrderIsNotShuffled()
        {
            LevelInfo level = PuzzleTests.Level("BCBC - =AA");
            Assert.IsFalse(new Puzzle(level, level.CreateState()).ShuffleAllowed);
        }
    }
}
