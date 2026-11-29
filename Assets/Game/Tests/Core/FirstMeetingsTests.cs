using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class FirstMeetingsTests
    {
        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text) => Files[key] = text;

            public void Delete(string key) => Files.Remove(key);
        }

        private sealed class Broken : ISaveStorage
        {
            public string Read(string key) => throw new IOException("unreadable");

            public void Write(string key, string text) => throw new IOException("disk full");

            public void Delete(string key) => throw new IOException("disk full");
        }

        [Test]
        public void A_case_is_met_once_and_kept()
        {
            var storage = new Storage();
            var book = new FirstMeetings(storage);
            Assert.IsFalse(book.Met(Meeting.UnneededMix));
            Assert.IsTrue(book.Meet(Meeting.UnneededMix));
            Assert.IsFalse(book.Meet(Meeting.UnneededMix));
            Assert.AreEqual("unneeded-mix", storage.Files[FirstMeetings.Key]);

            var again = new FirstMeetings(storage);
            Assert.IsTrue(again.Met(Meeting.UnneededMix));
            Assert.IsFalse(again.Met(Meeting.Hints));
            Assert.IsTrue(again.Meet(Meeting.Hints));
            Assert.AreEqual("hints,unneeded-mix", storage.Files[FirstMeetings.Key]);
        }

        [Test]
        public void The_spell_is_met_under_its_own_name()
        {
            var storage = new Storage();
            var book = new FirstMeetings(storage);
            Assert.IsTrue(book.Meet(Meeting.Hints));
            Assert.IsTrue(book.Meet(Meeting.Spell));
            Assert.AreEqual("hints,spell", storage.Files[FirstMeetings.Key]);
            var again = new FirstMeetings(storage);
            Assert.IsTrue(again.Met(Meeting.Spell));
            Assert.IsFalse(again.Met(Meeting.RecipeChecks));
            Assert.IsTrue(new Coaching(new FirstMeetings(new Storage())).ForSpell());
            var coaching = new Coaching(again);
            Assert.IsFalse(coaching.ForSpell());
        }

        [Test]
        public void Names_it_does_not_know_are_passed_over()
        {
            var met = new HashSet<Meeting>();
            FirstMeetings.Decode("recipe-checks,dead-end, a-later-case,hints", met);
            Assert.AreEqual(new[] { Meeting.Hints, Meeting.DeadEnd, Meeting.RecipeChecks }, met.OrderBy(m => m));
            Assert.AreEqual("hints,dead-end,recipe-checks", FirstMeetings.Encode(met));
        }

        [Test]
        public void A_storage_that_fails_costs_only_a_lesson_taught_again()
        {
            var book = new FirstMeetings(new Broken());
            Assert.IsFalse(book.Met(Meeting.Hints));
            Assert.IsTrue(book.Meet(Meeting.Hints));
            Assert.IsTrue(book.Met(Meeting.Hints));
        }

        [TestCase(2, 2)]
        [TestCase(3, 0)]
        public void A_brew_that_needs_an_unneeded_mix_has_its_lesson(int order, int brew)
        {
            string layout = OrderBook.At(order).Brews[brew].Layout;
            IReadOnlyList<Move> lesson = OrderBook.UnneededMixLesson(layout, PotionOrder.Capacity);
            Assert.IsTrue(lesson.Count >= 2, layout);

            var state = PuzzleState.Decode(layout, PotionOrder.Capacity);
            HashSet<int> needed = Recipe(state);
            bool unneeded = false;
            foreach (Move move in lesson)
            {
                PourResult result = state.Pour(move.From, move.To);
                Assert.IsTrue(result.Accepted, layout);
                unneeded |= result.MixedColor >= 0 && !needed.Contains(result.MixedColor);
            }

            Assert.IsTrue(unneeded, layout);
            int mixer = Enumerable.Range(0, state.BottleCount).First(state.IsMixer);
            Assert.AreEqual(mixer, lesson[^1].From);
            Assert.AreEqual(0, state.Size(mixer));
            Assert.AreEqual(OrderBook.ShortestOf(layout, PotionOrder.Capacity), lesson.Count + OrderBook.ShortestOf(state.Encode(PotionOrder.Capacity), PotionOrder.Capacity));
        }

        [Test]
        public void Among_the_handmade_brews_only_those_two_need_one()
        {
            for (int n = 0; n < OrderBook.Handmade; n++)
            {
                OrderCard card = OrderBook.At(n);
                for (int b = 0; b < card.Brews.Count; b++)
                {
                    bool needs = n == 2 && b == 2 || n == 3 && b == 0;
                    Assert.AreEqual(needs, OrderBook.UnneededMixLesson(card.Brews[b].Layout, PotionOrder.Capacity).Count > 0);
                }
            }
        }

        [Test]
        public void Among_the_handmade_brews_only_the_pilgrims_hearth_takes_two_mixes()
        {
            for (int n = 0; n < OrderBook.Handmade; n++)
            {
                OrderCard card = OrderBook.At(n);
                for (int b = 0; b < card.Brews.Count; b++)
                {
                    var state = PuzzleState.Decode(card.Brews[b].Layout, PotionOrder.Capacity);
                    Assert.AreEqual(n == 3 && b == 1, OrderBook.HasTwoMixes(state));
                }
            }
        }

        [Test]
        public void A_dead_end_is_proven_and_a_new_position_starts_the_search_anew()
        {
            LevelInfo level = OrderBook.At(2).LevelOf(2);
            var field = new FreeField(level);
            Think(field);
            Assert.IsFalse(field.DeadEnd);

            Move fatal = FirstFatalPour(field.Puzzle.State);
            Assert.AreEqual(TapKind.Selected, field.Tap(fatal.From).Kind);
            Assert.AreEqual(TapKind.Poured, field.Tap(fatal.To).Kind);
            Think(field);
            Assert.IsFalse(field.DeadEnd);
            field.PourShown();
            Think(field);
            Assert.IsTrue(field.DeadEnd);

            Assert.IsTrue(field.Undo());
            Think(field);
            Assert.IsFalse(field.DeadEnd);
        }

        private static void Think(FreeField field)
        {
            for (int i = 0; i < 200; i++)
            {
                field.Think(5000);
            }
        }

        private static Move FirstFatalPour(PuzzleState state)
        {
            foreach (Move move in Solver.OrderedMoves(state))
            {
                PuzzleState after = state.Clone();
                if (after.Pour(move.From, move.To).Accepted && !after.IsWon && Solver.Solve(after, FreeField.HintBudget) == SolveStatus.Unsolvable)
                {
                    return move;
                }
            }

            throw new InvalidOperationException("no fatal pour from this position");
        }

        private static HashSet<int> Recipe(PuzzleState state)
        {
            var colors = new HashSet<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                for (int i = 0; state.IsVial(b) && i < PuzzleState.MaxSlots; i++)
                {
                    if (state.RecipeAt(b, i) >= 0)
                    {
                        colors.Add(state.RecipeAt(b, i));
                    }
                }
            }

            return colors;
        }
    }
}
