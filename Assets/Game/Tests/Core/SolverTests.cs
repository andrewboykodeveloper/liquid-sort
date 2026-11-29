using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;

namespace LiquidSort.Core.Tests
{
    public class SolverTests
    {
        private static PuzzleState S(string layout, int capacity = 4) => PuzzleState.Decode(layout, capacity);

        [Test]
        public void ItSolvesTheWorkedExampleAndItsMovesWin()
        {
            PuzzleState start = S("BA AB -", 2);
            var solver = new Solver(start, 1000);
            Assert.AreEqual(SolveStatus.Solved, solver.Run());
            PuzzleState state = start.Clone();
            foreach (Move move in solver.Solution)
            {
                Assert.IsTrue(state.Pour(move.From, move.To).Accepted);
            }

            Assert.IsTrue(state.IsWon);
        }

        [Test]
        public void ItProvesADeadEndThatStillHasPours()
        {
            PuzzleState start = S("BCBC CBCB A A");
            Assert.IsTrue(start.HasAnyMove());
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(start, 10000));
        }

        [Test]
        public void RunningOutOfBudgetIsNotAProof()
        {
            PuzzleState start = LevelGenerator.Generate(new LevelSpec { Colors = 8 }, 3, 100000).State;
            var solver = new Solver(start, 2);
            SolveStatus status = solver.Run();
            Assert.AreNotEqual(SolveStatus.Unsolvable, status);
        }

        [Test]
        public void ItCanRunAFewPositionsAtATime()
        {
            PuzzleState start = S("BCBC CBCB A A");
            var solver = new Solver(start, 10000);
            int steps = 0;
            while (solver.Step(3) == SolveStatus.Running)
            {
                steps++;
            }

            Assert.AreEqual(SolveStatus.Unsolvable, solver.Status);
            Assert.IsTrue(steps > 1);
        }

        [Test]
        public void ALidThatCanNeverOpenIsADeadEnd()
        {
            Assert.AreEqual(SolveStatus.Unsolvable, Solver.Solve(S("BBA#A AAA BB -"), 10000));
        }

        [Test]
        public void InterchangeableBottlesAreOnePosition()
        {
            ulong[] scratch = new ulong[4];
            Assert.AreEqual(S("AB BA - -").CanonicalKey(scratch), S("- BA AB -").CanonicalKey(scratch));
            Assert.AreNotEqual(S("AB BA - -").CanonicalKey(scratch), S("BA BA - -").CanonicalKey(scratch));
            Assert.AreNotEqual(S("AB#C BA - -").CanonicalKey(scratch), S("BA AB#C - -").CanonicalKey(scratch));
        }

        [Test]
        public void TheGeneratorGivesTheSameLevelFromTheSameSeed()
        {
            var spec = new LevelSpec { Colors = 6, Hidden = 5, Lids = 1 };
            PuzzleState a = LevelGenerator.Generate(spec, 77, 100000).State;
            PuzzleState b = LevelGenerator.Generate(spec, 77, 100000).State;
            Assert.AreEqual(a.Encode(4), b.Encode(4));
            Assert.AreNotEqual(a.Encode(4), LevelGenerator.Generate(spec, 78, 100000).State.Encode(4));
        }

        [Test]
        public void AGeneratedLevelKeepsItsSpecAndIsSolved()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                int colors = 4 + (int)(seed % 5);
                var spec = new LevelSpec { Colors = colors, Hidden = (int)(seed % 4) * 2, Lids = colors >= 5 ? (int)(seed % 3) : 0 };
                GeneratedLevel made = LevelGenerator.Generate(spec, seed, 200000);
                PuzzleState state = made.State;
                Assert.AreEqual(spec.Colors + spec.Empties, state.BottleCount);
                Assert.AreEqual(spec.Colors, state.ColorCount);
                int[] counts = state.ColorCounts();
                for (int c = 0; c < spec.Colors; c++)
                {
                    Assert.AreEqual(4, counts[c]);
                }

                int hidden = 0;
                int lids = 0;
                for (int b = 0; b < state.BottleCount; b++)
                {
                    Assert.IsFalse(state.IsComplete(b));
                    int size = state.Size(b);
                    if (size > 0)
                    {
                        Assert.IsFalse(state.HiddenAt(b, size - 1));
                    }

                    for (int i = 0; i < size; i++)
                    {
                        hidden += state.HiddenAt(b, i) ? 1 : 0;
                    }

                    lids += state.LidColor(b) >= 0 ? 1 : 0;
                }

                Assert.AreEqual(spec.Hidden, hidden);
                Assert.AreEqual(spec.Lids, lids);
                Assert.AreEqual(SolveStatus.Solved, Solver.Solve(state, 200000));
            }
        }

        [Test]
        public void AReshuffleKeepsColorsAndFillsAndIsSolvable()
        {
            PuzzleState start = LevelGenerator.Generate(new LevelSpec { Colors = 5 }, 5, 100000).State;
            start.Pour(Solver.OrderedMoves(start)[0].From, Solver.OrderedMoves(start)[0].To);
            PuzzleState next = LevelGenerator.Reshuffle(start, new Pcg32(9), 50000, 10);
            Assert.IsNotNull(next);
            Assert.AreNotEqual(start, next);
            Assert.AreEqual(start.ColorCounts(), next.ColorCounts());
            for (int b = 0; b < start.BottleCount; b++)
            {
                Assert.AreEqual(start.Size(b), next.Size(b));
                if (start.IsComplete(b))
                {
                    Assert.IsTrue(next.IsComplete(b));
                }
            }

            Assert.AreEqual(SolveStatus.Solved, Solver.Solve(next, 50000));
        }

        [Test]
        public void AReshuffleOfOnlyCorkedBottlesFindsNothing()
        {
            Assert.IsNull(LevelGenerator.Reshuffle(S("AAAA BBBB -"), new Pcg32(1), 1000, 5));
        }
    }
}
