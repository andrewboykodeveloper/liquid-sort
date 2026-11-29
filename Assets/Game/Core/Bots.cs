using System.Collections.Generic;
using LiquidSort.Foundation;

namespace LiquidSort.Core
{
    public static class Bots
    {
        public static bool PlayGreedy(PuzzleState start, IRandom random, int maxMoves)
        {
            PuzzleState state = start.Clone();
            var seen = new HashSet<StateKey>();
            ulong[] scratch = new ulong[state.BottleCount];
            seen.Add(state.CanonicalKey(scratch));
            for (int move = 0; move < maxMoves; move++)
            {
                if (state.IsWon)
                {
                    return true;
                }

                int best = -1;
                int bestScore = int.MinValue;
                List<Move> moves = Candidates(state);
                for (int i = 0; i < moves.Count; i++)
                {
                    int score = Score(state, moves[i]) + random.Range(0, 10);
                    PuzzleState next = state.Clone();
                    next.Pour(moves[i].From, moves[i].To);
                    if (seen.Contains(next.CanonicalKey(scratch)))
                    {
                        score -= 1000;
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = i;
                    }
                }

                if (best < 0 || bestScore < -500)
                {
                    return false;
                }

                state.Pour(moves[best].From, moves[best].To);
                seen.Add(state.CanonicalKey(scratch));
            }

            return state.IsWon;
        }

        public static bool PlayRandom(PuzzleState start, IRandom random, int maxMoves)
        {
            PuzzleState state = start.Clone();
            for (int move = 0; move < maxMoves; move++)
            {
                if (state.IsWon)
                {
                    return true;
                }

                List<Move> moves = Candidates(state);
                if (moves.Count == 0)
                {
                    return false;
                }

                Move pick = moves[random.Range(0, moves.Count)];
                state.Pour(pick.From, pick.To);
            }

            return state.IsWon;
        }

        public static float GreedyWinRate(PuzzleState start, ulong seed, int runs, int maxMoves)
        {
            int won = 0;
            for (int r = 0; r < runs; r++)
            {
                if (PlayGreedy(start, new Pcg32(seed, (ulong)r), maxMoves))
                {
                    won++;
                }
            }

            return (float)won / runs;
        }

        public static LevelLabel LabelFor(float greedyWinRate)
        {
            return greedyWinRate >= 0.5f ? LevelLabel.Normal : greedyWinRate >= 0.2f ? LevelLabel.Hard : LevelLabel.VeryHard;
        }

        private static List<Move> Candidates(PuzzleState state)
        {
            var moves = new List<Move>();
            for (int from = 0; from < state.BottleCount; from++)
            {
                if (state.SourceRefusal(from) != Refusal.None)
                {
                    continue;
                }

                bool whole = state.TopRun(from) == state.Size(from);
                for (int to = 0; to < state.BottleCount; to++)
                {
                    bool swap = whole && state.IsEmpty(to) && !state.IsVial(to) && state.Capacity(to) == state.Capacity(from) && state.IsMixer(to) == state.IsMixer(from);
                    if (state.CanPour(from, to) && !swap)
                    {
                        moves.Add(new Move(from, to));
                    }
                }
            }

            return moves;
        }

        private static int Score(PuzzleState state, Move move)
        {
            int run = state.TopRun(move.From);
            int size = state.Size(move.From);
            int free = state.Free(move.To);
            if (state.IsVial(move.To))
            {
                return 120;
            }

            if (state.IsEmpty(move.To))
            {
                int empties = 0;
                for (int b = 0; b < state.BottleCount; b++)
                {
                    if (state.IsEmpty(b) && !state.IsClosed(b))
                    {
                        empties++;
                    }
                }

                return empties > 1 ? 10 : -15;
            }

            bool targetShownWhole = state.TopRun(move.To) == state.Size(move.To);
            if (targetShownWhole && free == run)
            {
                return 100;
            }

            int score = 40;
            if (run > free)
            {
                score -= 50;
            }
            else if (run == size)
            {
                score += 20;
            }

            return score;
        }
    }
}
