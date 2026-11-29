using System;
using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class CoachingTests
    {
        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text) => Files[key] = text;

            public void Delete(string key) => Files.Remove(key);
        }

        private static Coaching With(params Meeting[] met)
        {
            var book = new FirstMeetings(new Storage());
            foreach (Meeting meeting in met)
            {
                book.Meet(meeting);
            }

            return new Coaching(book);
        }

        private static FreeField Field(int order, int brew) => new(OrderBook.At(order).LevelOf(brew));

        private static string Brew(int order, int brew) => OrderBook.At(order).OrderId + "/" + brew;

        private static void Pour(FreeField field, Move move)
        {
            Assert.AreEqual(TapKind.Selected, field.Tap(move.From).Kind);
            Assert.AreEqual(TapKind.Poured, field.Tap(move.To).Kind);
            field.PourShown();
        }

        [Test]
        public void The_first_field_teaches_the_hint_once()
        {
            Coaching coaching = With();
            FreeField field = Field(0, 0);
            Assert.AreEqual(CoachTipKind.Hints, coaching.ForOrder(Brew(0, 0), 3, field).Kind);
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(0, 0), 3, field).Kind);
        }

        [Test]
        public void No_hint_is_taught_when_none_is_left()
        {
            Coaching coaching = With();
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(0, 0), 0, Field(0, 0)).Kind);
        }

        [Test]
        public void The_unneeded_mix_is_taught_pour_by_pour_and_once()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.RecipeChecks);
            FreeField field = Field(2, 2);
            IReadOnlyList<Move> lesson = OrderBook.UnneededMixLesson(field.Position, PotionOrder.Capacity);
            Assert.IsNotEmpty(lesson);
            foreach (Move move in lesson)
            {
                CoachTip tip = coaching.ForOrder(Brew(2, 2), 3, field);
                Assert.AreEqual(CoachTipKind.UnneededMix, tip.Kind);
                Assert.AreEqual(move, tip.Move);

                Assert.AreEqual(move, coaching.ForOrder(Brew(2, 2), 3, field).Move);
                Pour(field, move);
            }

            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
            Assert.IsFalse(coaching.InLesson);
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(3, 0), 3, Field(3, 0)).Kind);
        }

        [Test]
        public void A_tap_beside_the_spotlight_ends_the_lesson()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.RecipeChecks);
            FreeField field = Field(2, 2);
            Assert.AreEqual(CoachTipKind.UnneededMix, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
            coaching.PutAway();
            Assert.IsFalse(coaching.InLesson);
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
        }

        [Test]
        public void A_pour_of_the_players_own_ends_the_lesson()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.RecipeChecks);
            FreeField field = Field(2, 2);
            Move shown = coaching.ForOrder(Brew(2, 2), 3, field).Move;
            Pour(field, Solver.OrderedMoves(field.Puzzle.State).First(m => !m.Equals(shown) && field.Puzzle.State.Clone().Pour(m.From, m.To).Accepted));
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
            Assert.IsFalse(coaching.InLesson);
        }

        [Test]
        public void A_brew_resumed_in_its_middle_waits_for_its_start()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.RecipeChecks);
            FreeField field = Field(2, 2);
            Pour(field, Solver.OrderedMoves(field.Puzzle.State).First(m => field.Puzzle.State.Clone().Pour(m.From, m.To).Accepted));
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(2, 2), 3, field).Kind);

            field.Restart();
            Assert.AreEqual(CoachTipKind.UnneededMix, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
        }

        [Test]
        public void A_recipe_of_two_mixes_is_taught_once_from_its_start()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.UnneededMix, Meeting.RecipeChecks);
            FreeField field = Field(3, 1);
            Assert.AreEqual(CoachTipKind.TwoMixes, coaching.ForOrder(Brew(3, 1), 3, field).Kind);
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(3, 1), 3, field).Kind);
        }

        [Test]
        public void A_dead_end_comes_before_the_hint_and_once()
        {
            Coaching coaching = With();
            FreeField field = Field(2, 2);
            Pour(field, FirstFatalPour(field.Puzzle.State));
            for (int i = 0; i < 200; i++)
            {
                field.Think(5000);
            }

            Assert.IsTrue(field.DeadEnd);
            Assert.AreEqual(CoachTipKind.DeadEnd, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
            Assert.AreEqual(CoachTipKind.Hints, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(2, 2), 3, field).Kind);
        }

        [Test]
        public void Fog_is_taught_at_its_first_field_once()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.UnneededMix, Meeting.TwoMixes, Meeting.RecipeChecks);
            FreeField field = Field(OrderBook.Handmade, 0);
            CoachTip tip = coaching.ForOrder(Brew(OrderBook.Handmade, 0), 3, field);
            Assert.AreEqual(CoachTipKind.Fog, tip.Kind);
            Assert.AreEqual(Coaching.Fogged(field.Puzzle.State), tip.Move.From);
            Assert.IsTrue(Enumerable.Range(0, field.Puzzle.State.Size(tip.Move.From)).Any(i => field.Puzzle.State.HiddenAt(tip.Move.From, i)));
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(OrderBook.Handmade, 0), 3, field).Kind);
        }

        [Test]
        public void A_seal_is_taught_at_its_first_field_once()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.UnneededMix, Meeting.TwoMixes, Meeting.RecipeChecks, Meeting.Fog);
            int number = OrderBook.Handmade + 2;
            int brew = Enumerable.Range(0, 3).First(i => PuzzleState.Decode(OrderBook.At(number).Brews[i].Layout, PotionOrder.Capacity).HasLids);
            FreeField field = Field(number, brew);
            CoachTip tip = coaching.ForOrder(Brew(number, brew), 3, field);
            Assert.AreEqual(CoachTipKind.Seal, tip.Kind);
            Assert.IsTrue(field.Puzzle.State.IsClosed(tip.Move.From));
            Assert.AreEqual(CoachTipKind.None, coaching.ForOrder(Brew(number, brew), 3, field).Kind);
        }

        [Test]
        public void A_field_with_no_fog_teaches_none()
        {
            Coaching coaching = With(Meeting.Hints, Meeting.UnneededMix, Meeting.TwoMixes, Meeting.RecipeChecks);
            Assert.AreEqual(-1, Coaching.Fogged(Field(0, 0).Puzzle.State));
            Assert.AreNotEqual(CoachTipKind.Fog, coaching.ForOrder(Brew(0, 0), 3, Field(0, 0)).Kind);
        }

        [Test]
        public void The_first_layer_in_is_taught_once()
        {
            Coaching coaching = With();
            Assert.IsFalse(coaching.ForRecipe(0));
            Assert.IsTrue(coaching.ForRecipe(2));
            Assert.IsFalse(coaching.ForRecipe(3));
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
    }
}
