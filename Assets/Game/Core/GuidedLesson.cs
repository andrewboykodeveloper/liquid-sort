using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public sealed class GuidedLesson
    {
        private readonly PuzzleState _start;
        private readonly List<Route> _routes = new List<Route>();
        private readonly List<string> _places = new List<string>();
        private bool _moving;
        private int _stepBeforePour;
        private int _filledBeforePour;

        public GuidedLesson(LevelInfo level, IReadOnlyList<Move> witness)
            : this(level, witness, new int[0])
        {
        }

        public GuidedLesson(LevelInfo level, IReadOnlyList<Move> witness, IEnumerable<int> teachSteps)
            : this(level, new[] { witness }, teachSteps)
        {
        }

        public GuidedLesson(LevelInfo level, IReadOnlyList<IReadOnlyList<Move>> routes, IEnumerable<int> teachSteps)
        {
            Level = level;
            Hand = new LessonHand(teachSteps);
            _start = PuzzleState.Decode(level.Layout, level.Capacity);
            foreach (IReadOnlyList<Move> moves in routes)
            {
                if (moves.Count != routes[0].Count)
                {
                    throw new ArgumentException("the routes of a lesson are of one length");
                }

                var route = new Route(moves, _start, level.Capacity);
                _routes.Add(route);
                foreach (string place in route.Encoded)
                {
                    if (!_places.Contains(place))
                    {
                        _places.Add(place);
                    }
                }
            }

            Witness = routes[0];
            Goal = Witness[Witness.Count - 1].To;
            Reset();
        }

        public LevelInfo Level { get; }

        public IReadOnlyList<Move> Witness { get; }

        public LessonHand Hand { get; }

        public int Goal { get; }

        public int Capacity => Level.Capacity;

        public int Steps => 2 * Witness.Count;

        public Puzzle Puzzle { get; private set; }

        public IReadOnlyList<string> States => _routes[0].Encoded;

        public IReadOnlyList<string> Places => _places;

        public PotionCue Cue { get; private set; }

        public int HelpCount { get; private set; }

        public bool Moving => _moving;

        public bool Won => Poured(Puzzle.State) == Witness.Count;

        public int Filled => Puzzle.State.Size(Goal);

        public int FilledShown => _moving ? _filledBeforePour : Filled;

        public int Step
        {
            get
            {
                if (_moving)
                {
                    return _stepBeforePour;
                }

                int poured = Poured(Puzzle.State);
                if (poured < 0 || poured >= Witness.Count)
                {
                    return 0;
                }

                return 2 * poured + (Puzzle.Selected < 0 ? 1 : 2);
            }
        }

        public int Required
        {
            get
            {
                int step = Step;
                if (step == 0)
                {
                    return -1;
                }

                Move move = Next(step);
                return step % 2 == 1 ? move.From : move.To;
            }
        }

        public int Poured(PuzzleState state)
        {
            foreach (Route route in _routes)
            {
                for (int i = 0; i < route.States.Count; i++)
                {
                    if (route.States[i].Equals(state))
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        public int Depth(string encoded)
        {
            foreach (Route route in _routes)
            {
                int poured = route.Encoded.IndexOf(encoded);
                if (poured >= 0)
                {
                    return poured;
                }
            }

            return -1;
        }

        public PotionTap Tap(int bottle)
        {
            int step = Step;
            if (_moving || step == 0 || bottle < 0 || bottle >= Puzzle.State.BottleCount)
            {
                return new PotionTap(PotionTapKind.Ignored, bottle, default);
            }

            if (bottle == Puzzle.Selected)
            {
                Puzzle.Deselect();
                Cue = PotionCue.Step;
                EnterStep();
                return new PotionTap(PotionTapKind.Deselected, bottle, default);
            }

            if (!Accepts(bottle, step))
            {
                Cue = PotionCue.Wrong;
                Hand.Wrong(Required);
                return new PotionTap(PotionTapKind.Wrong, bottle, default);
            }

            int filled = Filled;
            TapOutcome outcome = Puzzle.Tap(bottle);
            if (outcome.Kind == TapKind.Selected)
            {
                Cue = PotionCue.Step;
                EnterStep();
                return new PotionTap(PotionTapKind.Selected, bottle, default);
            }

            if (outcome.Kind != TapKind.Poured)
            {
                Puzzle.Deselect();
                return new PotionTap(PotionTapKind.Ignored, bottle, default);
            }

            _stepBeforePour = step;
            _filledBeforePour = filled;
            _moving = true;
            Cue = PotionCue.Step;
            return new PotionTap(PotionTapKind.Poured, bottle, outcome.Pour);
        }

        public void PourShown()
        {
            _moving = false;
            Cue = PotionCue.Step;
            EnterStep();
        }

        public bool Help()
        {
            if (_moving || Step == 0)
            {
                return false;
            }

            Cue = PotionCue.Help;
            HelpCount++;
            Hand.Help(Required);
            return true;
        }

        public void Teach()
        {
            if (!_moving && Step > 0)
            {
                Hand.Teach(Required);
            }
        }

        public void Wait(float seconds)
        {
            if (!_moving)
            {
                Hand.Wait(seconds, Required);
            }
        }

        public void Settle()
        {
            _moving = false;
            Puzzle.Deselect();
            Cue = PotionCue.Step;
            EnterStep();
        }

        public void Reset()
        {
            Puzzle = new Puzzle(Level, _start);
            Hand.Reset();
            Settle();
        }

        public bool Restore(string encoded)
        {
            foreach (Route route in _routes)
            {
                int poured = route.Encoded.IndexOf(encoded);
                if (poured < 0)
                {
                    continue;
                }

                var history = new List<PuzzleState>();
                for (int i = 0; i < poured; i++)
                {
                    history.Add(route.States[i]);
                }

                Puzzle = poured == 0 ? new Puzzle(Level, _start) : Puzzle.Restore(Level, _start, route.States[poured], history, poured, false);
                Hand.Reset();
                Settle();
                return true;
            }

            return false;
        }

        private void EnterStep()
        {
            Hand.Enter(Step, Required);
        }

        private Move Next(int step)
        {
            int depth = (step - 1) / 2;
            PuzzleState state = Puzzle.State;
            Move? first = null;
            foreach (Route route in _routes)
            {
                if (!route.States[depth].Equals(state))
                {
                    continue;
                }

                Move move = route.Moves[depth];
                if (step % 2 == 1 || move.From == Puzzle.Selected)
                {
                    return move;
                }

                first ??= move;
            }

            return first ?? _routes[0].Moves[depth];
        }

        private bool Accepts(int bottle, int step)
        {
            if (step % 2 == 0)
            {
                return bottle == Required;
            }

            int depth = (step - 1) / 2;
            foreach (Route route in _routes)
            {
                if (route.States[depth].Equals(Puzzle.State) && route.Moves[depth].From == bottle)
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class Route
        {
            public Route(IReadOnlyList<Move> moves, PuzzleState start, int capacity)
            {
                Moves = moves;
                PuzzleState state = start.Clone();
                States.Add(state.Clone());
                foreach (Move move in moves)
                {
                    state.Pour(move.From, move.To);
                    States.Add(state.Clone());
                }

                foreach (PuzzleState s in States)
                {
                    Encoded.Add(s.Encode(capacity));
                }
            }

            public IReadOnlyList<Move> Moves { get; }

            public List<PuzzleState> States { get; } = new List<PuzzleState>();

            public List<string> Encoded { get; } = new List<string>();
        }
    }
}
