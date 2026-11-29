using System.Collections.Generic;
using LiquidSort.Foundation;

namespace LiquidSort.Core
{
    public enum TapKind
    {
        Ignored,
        Selected,
        Deselected,
        Poured,
        Refused,
        Reselected,
    }

    public readonly struct TapOutcome
    {
        public TapOutcome(TapKind kind, int bottle, Refusal refusal, PourResult pour)
        {
            Kind = kind;
            Bottle = bottle;
            Refusal = refusal;
            Pour = pour;
        }

        public TapKind Kind { get; }

        public int Bottle { get; }

        public Refusal Refusal { get; }

        public PourResult Pour { get; }
    }

    public sealed class Puzzle
    {
        private readonly List<PuzzleState> _history = new List<PuzzleState>();
        private int _hintStep;

        public Puzzle(LevelInfo level, PuzzleState start)
        {
            Level = level;
            Start = start.Clone();
            State = start.Clone();
            _hintStep = level.Hint.Count > 0 ? 0 : -1;
        }

        public LevelInfo Level { get; }

        public PuzzleState Start { get; }

        public PuzzleState State { get; private set; }

        public int Selected { get; private set; } = -1;

        public int Moves { get; private set; }

        public bool BottleAdded { get; private set; }

        public IReadOnlyList<PuzzleState> History => _history;

        public bool CanUndo => _history.Count > 0;

        public bool CanAddBottle => !BottleAdded && State.BottleCount < PuzzleState.MaxBottles;

        public bool ShuffleAllowed => !Start.HasHidden && !Start.HasLids && !Start.HasMixer && !Start.HasVials;

        public int HintBottle
        {
            get
            {
                if (_hintStep < 0 || _hintStep >= Level.Hint.Count)
                {
                    return -1;
                }

                Move move = Level.Hint[_hintStep];
                return Selected == move.From ? move.To : move.From;
            }
        }

        public static Puzzle Restore(LevelInfo level, PuzzleState start, PuzzleState state, IEnumerable<PuzzleState> history, int moves, bool bottleAdded)
        {
            var puzzle = new Puzzle(level, start)
            {
                State = state.Clone(),
                Moves = moves,
                BottleAdded = bottleAdded,
                _hintStep = -1,
            };
            foreach (PuzzleState past in history)
            {
                puzzle._history.Add(past.Clone());
            }

            return puzzle;
        }

        public TapOutcome Tap(int bottle)
        {
            if (bottle < 0 || bottle >= State.BottleCount)
            {
                return Deselect();
            }

            if (Selected < 0)
            {
                Refusal refusal = State.SourceRefusal(bottle);
                if (refusal != Refusal.None)
                {
                    return new TapOutcome(TapKind.Refused, bottle, refusal, default);
                }

                Selected = bottle;
                return new TapOutcome(TapKind.Selected, bottle, Refusal.None, default);
            }

            if (bottle == Selected)
            {
                return Deselect();
            }

            Refusal check = State.Check(Selected, bottle);
            if (check == Refusal.None)
            {
                PuzzleState before = State.Clone();
                int from = Selected;
                PourResult result = State.Pour(from, bottle);
                _history.Add(before);
                Moves++;
                Selected = -1;
                AdvanceHint(from, bottle);
                return new TapOutcome(TapKind.Poured, bottle, Refusal.None, result);
            }

            if (State.SourceRefusal(bottle) == Refusal.None)
            {
                Selected = bottle;
                return new TapOutcome(TapKind.Reselected, bottle, check, default);
            }

            return new TapOutcome(TapKind.Refused, bottle, check, default);
        }

        public TapOutcome Deselect()
        {
            if (Selected < 0)
            {
                return new TapOutcome(TapKind.Ignored, -1, Refusal.None, default);
            }

            int was = Selected;
            Selected = -1;
            return new TapOutcome(TapKind.Deselected, was, Refusal.None, default);
        }

        public bool Undo()
        {
            if (_history.Count == 0)
            {
                return false;
            }

            State = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            Selected = -1;
            _hintStep = -1;
            return true;
        }

        public bool AddBottle(int capacity)
        {
            if (!CanAddBottle)
            {
                return false;
            }

            State = State.WithEmptyBottle(capacity);
            for (int i = 0; i < _history.Count; i++)
            {
                _history[i] = _history[i].WithEmptyBottle(capacity);
            }

            BottleAdded = true;
            Selected = -1;
            _hintStep = -1;
            return true;
        }

        public bool Shuffle(IRandom random, int budget, int tries)
        {
            if (!ShuffleAllowed)
            {
                return false;
            }

            PuzzleState next = LevelGenerator.Reshuffle(State, random, budget, tries);
            if (next == null)
            {
                return false;
            }

            State = next;
            _history.Clear();
            Selected = -1;
            _hintStep = -1;
            return true;
        }

        private void AdvanceHint(int from, int to)
        {
            if (_hintStep < 0)
            {
                return;
            }

            Move expected = Level.Hint[_hintStep];
            _hintStep = expected.From == from && expected.To == to ? _hintStep + 1 : -1;
        }
    }
}
