using System.Collections.Generic;

namespace LiquidSort.Core
{
    public enum FieldNotice
    {
        None,
        Hint,
        NoHint,
        Refused,
    }

    public enum ForecastKind
    {
        None,
        Mix,
        Pour,
        Refused,
    }

    public readonly struct FieldForecast
    {
        public FieldForecast(ForecastKind kind, MixRecipe recipe, int color, int portions, int target)
        {
            Kind = kind;
            Recipe = recipe;
            Color = color;
            Portions = portions;
            Target = target;
        }

        public ForecastKind Kind { get; }

        public MixRecipe Recipe { get; }

        public int Color { get; }

        public int Portions { get; }

        public int Target { get; }
    }

    public sealed class FreeField
    {
        public const int HintBudget = 100000;

        private readonly PuzzleState _start;
        private bool _moving;
        private Solver _deadSearch;
        private int _deadRevision = -1;
        private int _deadMoves = -1;

        public FreeField(LevelInfo level)
        {
            Level = level;
            _start = PuzzleState.Decode(level.Layout, level.Capacity);
            Mixer = -1;
            Goal = -1;
            for (int b = 0; b < _start.BottleCount; b++)
            {
                if (_start.IsMixer(b))
                {
                    Mixer = b;
                }

                if (_start.IsVial(b) && Goal < 0)
                {
                    Goal = b;
                }
            }

            Puzzle = new Puzzle(level, _start);
        }

        public LevelInfo Level { get; }

        public Puzzle Puzzle { get; private set; }

        public int Mixer { get; }

        public int Goal { get; }

        public PuzzleState Start => _start;

        public bool Moving => _moving;

        public int Revision { get; private set; }

        public bool Won => Puzzle.State.IsWon;

        public int Moves => Puzzle.History.Count;

        public string Position => Puzzle.State.Encode(Level.Capacity);

        public IReadOnlyList<string> History
        {
            get
            {
                var history = new List<string>();
                foreach (PuzzleState state in Puzzle.History)
                {
                    history.Add(state.Encode(Level.Capacity));
                }

                return history;
            }
        }

        public FieldNotice Notice { get; private set; }

        public Move HintMove { get; private set; }

        public bool HintShown => Notice == FieldNotice.Hint;

        public int HintVessel => !HintShown ? -1 : Puzzle.Selected == HintMove.From ? HintMove.To : HintMove.From;

        public int HintCount { get; private set; }

        public int RefusedVessel { get; private set; } = -1;

        public Refusal RefusedWhy { get; private set; }

        public TapOutcome Tap(int bottle)
        {
            if (_moving)
            {
                return new TapOutcome(TapKind.Ignored, bottle, Refusal.None, default);
            }

            Move hint = HintShown ? HintMove : default;
            bool hinted = HintShown;
            bool pouring = Puzzle.Selected >= 0;
            TapOutcome outcome = Puzzle.Tap(bottle);
            Notice = FieldNotice.None;
            RefusedVessel = -1;
            switch (outcome.Kind)
            {
                case TapKind.Selected when hinted && bottle == hint.From:
                    Notice = FieldNotice.Hint;
                    break;
                case TapKind.Refused when pouring && bottle >= 0:
                    Notice = FieldNotice.Refused;
                    RefusedVessel = bottle;
                    RefusedWhy = outcome.Refusal;
                    break;
                case TapKind.Poured:
                    _moving = true;
                    break;
            }

            return outcome;
        }

        public void PourShown()
        {
            _moving = false;
        }

        public bool Undo()
        {
            if (_moving || !Puzzle.CanUndo)
            {
                return false;
            }

            Puzzle.Undo();
            Changed();
            return true;
        }

        public void Restart()
        {
            _moving = false;
            Puzzle = new Puzzle(Level, _start);
            Changed();
        }

        public bool Restore(string position, IReadOnlyList<string> history)
        {
            List<PuzzleState> chain = Chain(position, history);
            if (chain == null)
            {
                return false;
            }

            var states = new List<PuzzleState>();
            for (int i = 0; i < chain.Count - 1; i++)
            {
                states.Add(chain[i]);
            }

            _moving = false;
            Puzzle = chain.Count == 1 ? new Puzzle(Level, _start) : Puzzle.Restore(Level, _start, chain[chain.Count - 1], states, states.Count, false);
            Changed();
            return true;
        }

        public bool IsChain(string position, IReadOnlyList<string> history)
        {
            return Chain(position, history) != null;
        }

        public bool AskHint()
        {
            if (_moving || Puzzle.State.IsWon)
            {
                return false;
            }

            Puzzle.Deselect();
            RefusedVessel = -1;
            HintCount++;
            var solver = new Solver(Puzzle.State, HintBudget);
            if (solver.Run() == SolveStatus.Solved && solver.Solution.Count > 0)
            {
                HintMove = solver.Solution[0];
                Notice = FieldNotice.Hint;
                return true;
            }

            Notice = FieldNotice.NoHint;
            return false;
        }

        public bool DeadEnd { get; private set; }

        public void Think(int positions)
        {
            if (_moving || Puzzle.State.IsWon)
            {
                DeadEnd = false;
                return;
            }

            if (_deadSearch == null || _deadRevision != Revision || _deadMoves != Moves)
            {
                _deadSearch = new Solver(Puzzle.State, HintBudget);
                _deadRevision = Revision;
                _deadMoves = Moves;
                DeadEnd = false;
            }

            if (_deadSearch.Status == SolveStatus.Running)
            {
                DeadEnd = _deadSearch.Step(positions) == SolveStatus.Unsolvable;
            }
        }

        public void Settle()
        {
            _moving = false;
            Puzzle.Deselect();
            Notice = FieldNotice.None;
            RefusedVessel = -1;
        }

        public FieldForecast Forecast()
        {
            PuzzleState state = Puzzle.State;
            int from = Puzzle.Selected;
            if (_moving || Mixer < 0 || from < 0 || from == Mixer)
            {
                return default;
            }

            if (MixTable.TryPreview(state, from, Mixer, out MixPreview mix))
            {
                return new FieldForecast(ForecastKind.Mix, mix.Recipe, mix.Recipe.Result, mix.Portions, Mixer);
            }

            if (!state.CanPour(from, Mixer))
            {
                return new FieldForecast(ForecastKind.Refused, default, state.TopColor(from), 0, Mixer);
            }

            PuzzleState copy = state.Clone();
            PourResult pour = copy.Pour(from, Mixer);
            int portions = 0;
            for (int i = 0; i < copy.Size(Mixer); i++)
            {
                if (copy.ColorAt(Mixer, i) == pour.Color)
                {
                    portions++;
                }
            }

            return new FieldForecast(ForecastKind.Pour, default, pour.Color, portions, Mixer);
        }

        private void Changed()
        {
            Revision++;
            Notice = FieldNotice.None;
            RefusedVessel = -1;
        }

        private List<PuzzleState> Chain(string position, IReadOnlyList<string> history)
        {
            string layout = _start.Encode(Level.Capacity);
            if (history.Count == 0)
            {
                return position == layout ? new List<PuzzleState> { _start.Clone() } : null;
            }

            if (history[0] != layout)
            {
                return null;
            }

            var chain = new List<PuzzleState> { _start.Clone() };
            for (int i = 1; i <= history.Count; i++)
            {
                PuzzleState next = Next(chain[chain.Count - 1], i < history.Count ? history[i] : position);
                if (next == null)
                {
                    return null;
                }

                chain.Add(next);
            }

            return chain;
        }

        private PuzzleState Next(PuzzleState state, string encoded)
        {
            for (int a = 0; a < state.BottleCount; a++)
            {
                for (int b = 0; b < state.BottleCount; b++)
                {
                    if (a == b || !state.CanPour(a, b))
                    {
                        continue;
                    }

                    PuzzleState next = state.Clone();
                    next.Pour(a, b);
                    if (next.Encode(Level.Capacity) == encoded)
                    {
                        return next;
                    }
                }
            }

            return null;
        }
    }
}
