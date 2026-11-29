using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public enum CoachTipKind
    {
        None,
        Hints,
        UnneededMix,
        TwoMixes,
        DeadEnd,
        RecipeChecks,
        Fog,
        Seal,
    }

    public readonly struct CoachTip
    {
        public CoachTip(CoachTipKind kind, Move move = default)
        {
            Kind = kind;
            Move = move;
        }

        public CoachTipKind Kind { get; }

        public Move Move { get; }
    }

    public sealed class Coaching
    {
        private readonly FirstMeetings _meetings;
        private string _brew;
        private IReadOnlyList<Move> _lesson = Array.Empty<Move>();
        private int _at = -1;
        private PuzzleState _expected;

        public Coaching(FirstMeetings meetings)
        {
            _meetings = meetings;
        }

        public bool InLesson => _at >= 0;

        public CoachTip ForOrder(string brew, int hintsLeft, FreeField field)
        {
            if (field.DeadEnd && _meetings.Meet(Meeting.DeadEnd))
            {
                return new CoachTip(CoachTipKind.DeadEnd);
            }

            if (hintsLeft > 0 && _meetings.Meet(Meeting.Hints))
            {
                return new CoachTip(CoachTipKind.Hints);
            }

            int fogged = Fogged(field.Puzzle.State);
            if (field.Moves == 0 && fogged >= 0 && _meetings.Meet(Meeting.Fog))
            {
                return new CoachTip(CoachTipKind.Fog, new Move(fogged, fogged));
            }

            int sealedFlask = Sealed(field.Puzzle.State);
            if (field.Moves == 0 && sealedFlask >= 0 && _meetings.Meet(Meeting.Seal))
            {
                return new CoachTip(CoachTipKind.Seal, new Move(sealedFlask, sealedFlask));
            }

            if (LessonStep(brew, field, out Move move))
            {
                return new CoachTip(CoachTipKind.UnneededMix, move);
            }

            if (field.Moves == 0 && OrderBook.HasTwoMixes(field.Start) && _meetings.Meet(Meeting.TwoMixes))
            {
                return new CoachTip(CoachTipKind.TwoMixes);
            }

            return ForRecipe(field.Goal >= 0 ? field.Puzzle.State.Size(field.Goal) : 0) ? new CoachTip(CoachTipKind.RecipeChecks) : default;
        }

        public bool ForRecipe(int filled)
        {
            return filled > 0 && _meetings.Meet(Meeting.RecipeChecks);
        }

        public bool ForSpell()
        {
            return _meetings.Meet(Meeting.Spell);
        }

        public Meeting? NewIn(OrderCard card)
        {
            if (card.Holds(Meeting.Fog) && !_meetings.Met(Meeting.Fog))
            {
                return Meeting.Fog;
            }

            if (card.Holds(Meeting.Seal) && !_meetings.Met(Meeting.Seal))
            {
                return Meeting.Seal;
            }

            return null;
        }

        public static int Fogged(PuzzleState state)
        {
            for (int b = 0; b < state.BottleCount; b++)
            {
                for (int i = 0; i < state.Size(b); i++)
                {
                    if (state.HiddenAt(b, i))
                    {
                        return b;
                    }
                }
            }

            return -1;
        }

        public static int Sealed(PuzzleState state)
        {
            for (int b = 0; b < state.BottleCount; b++)
            {
                if (state.IsClosed(b))
                {
                    return b;
                }
            }

            return -1;
        }

        public void PutAway()
        {
            _at = -1;
        }

        private bool LessonStep(string brew, FreeField field, out Move move)
        {
            move = default;
            if (brew != _brew || _at < 0 && field.Moves == 0 && !_meetings.Met(Meeting.UnneededMix))
            {
                _brew = brew;
                _at = -1;
                _lesson = Array.Empty<Move>();
                if (!_meetings.Met(Meeting.UnneededMix) && field.Moves == 0)
                {
                    _lesson = OrderBook.UnneededMixLesson(field.Position, field.Level.Capacity);
                    if (_lesson.Count > 0)
                    {
                        _meetings.Meet(Meeting.UnneededMix);
                        _at = 0;
                        _expected = field.Puzzle.State.Clone();
                    }
                }
            }

            if (_at < 0)
            {
                return false;
            }

            if (field.Moves == _at + 1)
            {
                PuzzleState after = _expected.Clone();
                after.Pour(_lesson[_at].From, _lesson[_at].To);
                if (after.Encode(field.Level.Capacity) != field.Position)
                {
                    _at = -1;
                    return false;
                }

                _expected = after;
                _at++;
            }

            if (_at >= _lesson.Count || field.Moves != _at)
            {
                _at = -1;
                return false;
            }

            move = _lesson[_at];
            return true;
        }
    }
}
