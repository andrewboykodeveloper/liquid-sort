using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;

namespace LiquidSort.Core.Tests
{
    public class DataTests
    {
        private static string Data(string file, [CallerFilePath] string here = "") =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Data", file));

        private static readonly LevelBook Book = new(Data("Levels.csv"));

        [Test]
        public void TheChainHasThirtyLevelsWithUniqueIds()
        {
            Assert.AreEqual(30, Book.Count);
            Assert.AreEqual(Book.Count, Book.All.Select(l => l.Id).Distinct().Count());
            foreach (LevelInfo l in Book.All)
            {
                Assert.IsTrue(l.Revision >= 1);
            }
        }

        [Test]
        public void EveryLevelIsWholeAndStartsUnsorted()
        {
            foreach (LevelInfo level in Book.All)
            {
                PuzzleState state = level.CreateState();
                int[] counts = state.ColorCounts();
                foreach (int c in counts.Where(c => c > 0))
                {
                    Assert.AreEqual(0, c % level.Capacity);
                }

                for (int b = 0; b < state.BottleCount; b++)
                {
                    Assert.AreEqual(level.Capacity, state.Capacity(b));
                    Assert.IsFalse(state.IsComplete(b), $"{level.Id}: bottle {b} starts corked");
                    int size = state.Size(b);
                    if (size > 0)
                    {
                        Assert.IsFalse(state.HiddenAt(b, size - 1), $"{level.Id}: bottle {b} hides its top");
                    }

                    if (state.LidColor(b) >= 0)
                    {
                        Assert.IsFalse(Enumerable.Range(0, size).Any(i => state.ColorAt(b, i) == state.LidColor(b)), $"{level.Id}: bottle {b} holds the color its lid waits for");
                    }
                }

                Assert.IsTrue(state.HasAnyMove(), level.Id);
            }
        }

        [Test]
        public void TheSolverSolvesEveryLevel()
        {
            foreach (LevelInfo level in Book.All)
            {
                Assert.IsTrue(Solver.Solve(level.CreateState(), 400000) == SolveStatus.Solved, level.Id);
            }
        }

        [Test]
        public void TheLessonHintsAreLegalAndWin()
        {
            foreach (LevelInfo level in Book.All.Where(l => l.Hint.Count > 0))
            {
                PuzzleState state = level.CreateState();
                foreach (Move move in level.Hint)
                {
                    Assert.IsTrue(state.Pour(move.From, move.To).Accepted, $"{level.Id}: {move}");
                }

                Assert.IsTrue(state.IsWon, level.Id);
            }
        }

        [Test]
        public void EachRuleIsIntroducedOnceWithItsTip()
        {
            LevelInfo firstHidden = Book.All.First(l => l.CreateState().HasHidden);
            LevelInfo firstLid = Book.All.First(l => l.CreateState().HasLids);
            Assert.AreEqual(TipKind.Hidden, firstHidden.Tip);
            Assert.AreEqual(TipKind.Lid, firstLid.Tip);
            Assert.AreEqual(10, firstHidden.Number);
            Assert.AreEqual(18, firstLid.Number);
            Assert.AreEqual(new[] { TipKind.Pour, TipKind.Match, TipKind.Refusal, TipKind.Buffer, TipKind.Undo, TipKind.Helpers }, Book.All.Take(6).Select(l => l.Tip));
        }

        [Test]
        public void TheCurveRisesWithBreathers()
        {
            var labels = Book.All.Select(l => l.Label).ToList();
            foreach (LevelLabel l in labels.Take(8))
            {
                Assert.AreEqual(LevelLabel.Normal, l);
            }

            CollectionAssert.Contains(labels.Skip(25), LevelLabel.VeryHard);
            Assert.AreEqual(LevelLabel.Normal, Book.Level(10).Label);
            Assert.AreEqual(LevelLabel.Normal, Book.Level(18).Label);
            Assert.AreEqual(LevelLabel.Normal, Book.Level(26).Label);
            Assert.IsTrue(Book.All.Take(15).Average(l => l.CreateState().ColorCount) < Book.All.Skip(15).Average(l => l.CreateState().ColorCount));
        }

        [Test]
        public void TheLabelsMatchTheBotsOnTheLevels()
        {
            foreach (LevelInfo level in Book.All.Skip(3))
            {
                float rate = Bots.GreedyWinRate(level.CreateState(), level.Seed, 120, 300);
                Assert.AreEqual(level.Label, Bots.LabelFor(rate));
            }
        }

        private static readonly LevelBook Orders = new(Data("Orders.csv"), GameMode.Orders);

        [Test]
        public void EveryOrderHasVialsItsShelfCanFillAndAVisitorWithLines()
        {
            Assert.AreEqual(3, Orders.Count);
            var keys = Csv.Parse(Data("Localization.csv")).Skip(1).Select(r => r[0]).ToHashSet();
            foreach (LevelInfo level in Orders.All)
            {
                PuzzleState state = level.CreateState();
                Assert.AreEqual(GameMode.Orders, level.Mode);
                Assert.IsTrue(state.HasVials, level.Id);
                Assert.IsNotNull(level.Visit);
                foreach (string k in level.Visit!.Keys)
                {
                    CollectionAssert.Contains(keys, k);
                }

                Assert.IsTrue(Solver.Solve(state, 400000) == SolveStatus.Solved, level.Id);
            }

            Assert.AreEqual(TipKind.Vial, Orders.Level(1).Tip);
            Assert.AreEqual(TipKind.Cauldron, Orders.Level(2).Tip);
            CollectionAssert.Contains(keys, Visit.Stranger);
            CollectionAssert.Contains(keys, Visit.StrangerRequest);
            CollectionAssert.Contains(keys, Visit.StrangerPotion);
            CollectionAssert.Contains(keys, Visit.StrangerThanks);
        }

        [Test]
        public void EveryTextHasBothLanguagesAndTheSameSlots()
        {
            List<List<string>> rows = Csv.Parse(Data("Localization.csv"));
            Assert.AreEqual(new[] { "key", "en", "ru" }, rows[0]);
            foreach (List<string> row in rows.Skip(1))
            {
                Assert.AreEqual(3, row.Count);
                Assert.IsFalse(string.IsNullOrWhiteSpace(row[1]), row[0]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(row[2]), row[0]);
                Assert.AreEqual(Slots(row[1]), Slots(row[2]));
            }

            Assert.AreEqual(rows.Count - 1, rows.Skip(1).Select(r => r[0]).Distinct().Count());
        }

        [Test]
        public void EveryConfigRowIsANumber()
        {
            foreach (List<string> row in Csv.Parse(Data("Config.csv")).Skip(1))
            {
                Assert.AreEqual(2, row.Count);
                Assert.IsTrue(double.TryParse(row[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _), row[0]);
            }
        }

        private static string Slots(string text) =>
            string.Join(",", System.Text.RegularExpressions.Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).OrderBy(s => s));
    }
}
