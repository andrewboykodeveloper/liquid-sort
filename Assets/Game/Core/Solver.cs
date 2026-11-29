using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public readonly struct Move : IEquatable<Move>
    {
        public Move(int from, int to)
        {
            From = from;
            To = to;
        }

        public int From { get; }

        public int To { get; }

        public bool Equals(Move other)
        {
            return From == other.From && To == other.To;
        }

        public override bool Equals(object obj)
        {
            return obj is Move other && Equals(other);
        }

        public override int GetHashCode()
        {
            return From * 397 ^ To;
        }

        public override string ToString()
        {
            return $"{From}>{To}";
        }
    }

    public enum SolveStatus
    {
        Running,
        Solved,
        Unsolvable,
        Unknown,
    }

    public sealed class Solver
    {
        private readonly HashSet<StateKey> _seen = new HashSet<StateKey>();
        private readonly List<Frame> _stack = new List<Frame>();
        private readonly List<Move> _solution = new List<Move>();
        private readonly ulong[] _scratch;
        private readonly int _budget;

        public Solver(PuzzleState start, int budget)
        {
            _budget = Math.Max(1, budget);
            _scratch = new ulong[Math.Max(1, start.BottleCount)];
            if (start.IsWon)
            {
                Status = SolveStatus.Solved;
                return;
            }

            PuzzleState state = start.Clone();
            _seen.Add(state.CanonicalKey(_scratch));
            _stack.Add(new Frame(state, OrderedMoves(state)));
        }

        public SolveStatus Status { get; private set; } = SolveStatus.Running;

        public int Explored => _seen.Count;

        public IReadOnlyList<Move> Solution => _solution;

        public static SolveStatus Solve(PuzzleState start, int budget)
        {
            return new Solver(start, budget).Run();
        }

        public SolveStatus Run()
        {
            while (Status == SolveStatus.Running)
            {
                Step(int.MaxValue);
            }

            return Status;
        }

        public SolveStatus Step(int maxPositions)
        {
            int steps = 0;
            while (Status == SolveStatus.Running && steps < maxPositions)
            {
                if (_stack.Count == 0)
                {
                    Status = SolveStatus.Unsolvable;
                    break;
                }

                Frame frame = _stack[_stack.Count - 1];
                if (frame.Next >= frame.Moves.Count)
                {
                    _stack.RemoveAt(_stack.Count - 1);
                    continue;
                }

                Move move = frame.Moves[frame.Next++];
                PuzzleState next = frame.State.Clone();
                PourResult result = next.Pour(move.From, move.To);
                steps++;
                if (result.Won)
                {
                    foreach (Frame f in _stack)
                    {
                        _solution.Add(f.Moves[f.Next - 1]);
                    }

                    Status = SolveStatus.Solved;
                    break;
                }

                if (!_seen.Add(next.CanonicalKey(_scratch)))
                {
                    continue;
                }

                if (_seen.Count >= _budget)
                {
                    Status = SolveStatus.Unknown;
                    break;
                }

                _stack.Add(new Frame(next, OrderedMoves(next)));
            }

            return Status;
        }

        public static List<Move> OrderedMoves(PuzzleState state)
        {
            var moves = new List<(Move Move, int Score)>();
            int n = state.BottleCount;
            for (int from = 0; from < n; from++)
            {
                if (state.SourceRefusal(from) != Refusal.None)
                {
                    continue;
                }

                int run = state.TopRun(from);
                bool whole = run == state.Size(from);
                int emptySeen = -1;
                for (int to = 0; to < n; to++)
                {
                    if (!state.CanPour(from, to))
                    {
                        continue;
                    }

                    int score;
                    if (state.IsVial(to))
                    {
                        score = 200;
                    }
                    else if (state.IsEmpty(to))
                    {
                        if (whole && state.Capacity(to) == state.Capacity(from) && state.IsMixer(to) == state.IsMixer(from))
                        {
                            continue;
                        }

                        if (emptySeen >= 0 && state.Capacity(emptySeen) == state.Capacity(to) && state.IsMixer(emptySeen) == state.IsMixer(to))
                        {
                            continue;
                        }

                        emptySeen = to;
                        score = 10;
                    }
                    else if (state.TopColor(to) != state.TopColor(from))
                    {
                        score = 60;
                    }
                    else
                    {
                        int free = state.Free(to);
                        score = 50;
                        if (free == run && state.TopRun(to) == state.Size(to))
                        {
                            score = 100;
                        }
                        else if (run > free)
                        {
                            score = 30;
                        }
                        else if (whole)
                        {
                            score = 70;
                        }
                    }

                    moves.Add((new Move(from, to), score));
                }
            }

            moves.Sort((x, y) => y.Score != x.Score ? y.Score.CompareTo(x.Score) : x.Move.From != y.Move.From ? x.Move.From.CompareTo(y.Move.From) : x.Move.To.CompareTo(y.Move.To));
            var ordered = new List<Move>(moves.Count);
            foreach ((Move Move, int Score) m in moves)
            {
                ordered.Add(m.Move);
            }

            return ordered;
        }

        private sealed class Frame
        {
            public Frame(PuzzleState state, List<Move> moves)
            {
                State = state;
                Moves = moves;
            }

            public PuzzleState State { get; }

            public List<Move> Moves { get; }

            public int Next { get; set; }
        }
    }
}
