using System;
using System.Collections.Generic;
using LiquidSort.Foundation;

namespace LiquidSort.Core
{
    public sealed class LevelSpec
    {
        public int Colors { get; set; } = 4;

        public int Capacity { get; set; } = 4;

        public int Empties { get; set; } = 2;

        public int Hidden { get; set; }

        public int Lids { get; set; }

        public int MaxRun { get; set; } = 2;

        public override string ToString()
        {
            return $"{Colors} colors, {Empties} empty, {Hidden} hidden, {Lids} lids";
        }
    }

    public sealed class OrderSpec
    {
        public List<int[]> Recipes { get; set; } = new List<int[]>();

        public int[] Noise { get; set; } = new int[0];

        public int Capacity { get; set; } = 4;

        public int Empties { get; set; } = 1;

        public int MaxRun { get; set; } = 2;

        public bool NeedsCauldron
        {
            get
            {
                foreach (int[] recipe in Recipes)
                {
                    foreach (int color in recipe)
                    {
                        if (!PuzzleState.IsPrimary(color))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        public static OrderSpec Random(IRandom random, int vials)
        {
            var spec = new OrderSpec();
            int[] colors = new[] { PuzzleState.Red, PuzzleState.Blue, PuzzleState.Yellow, PuzzleState.Green, PuzzleState.Purple, PuzzleState.Orange };
            for (int v = 0; v < vials; v++)
            {
                int low = colors[random.Range(0, colors.Length)];
                int high = colors[random.Range(0, colors.Length)];
                while (high == low)
                {
                    high = colors[random.Range(0, colors.Length)];
                }

                spec.Recipes.Add(new[] { low, low, high, high });
            }

            spec.Noise = new[] { 6, 6, 7, 7 };
            return spec;
        }

        public override string ToString()
        {
            return $"{Recipes.Count} vials, {Noise.Length} noise";
        }
    }

    public sealed class PaletteSpec
    {
        public int[] Keep { get; set; } = new int[0];

        public int[] Make { get; set; } = new int[0];

        public int Capacity { get; set; } = 4;

        public int Empties { get; set; } = 2;

        public int MaxRun { get; set; } = 2;

        public IReadOnlyList<Goal> Goals
        {
            get
            {
                var goals = new List<Goal>();
                foreach (int make in Make)
                {
                    goals.Add(new Goal(make, Capacity));
                }

                return goals;
            }
        }

        public override string ToString()
        {
            return $"keep {string.Join("+", Keep)}, make {string.Join("+", Make)}, {Empties} empty";
        }
    }

    public sealed class GeneratedLevel
    {
        public GeneratedLevel(PuzzleState state, int tries, int explored, int solutionLength)
        {
            State = state;
            Tries = tries;
            Explored = explored;
            SolutionLength = solutionLength;
        }

        public PuzzleState State { get; }

        public int Tries { get; }

        public int Explored { get; }

        public int SolutionLength { get; }
    }

    public static class LevelGenerator
    {
        public static GeneratedLevel Generate(LevelSpec spec, ulong seed, int budget, int maxTries = 300)
        {
            if (spec.Colors < 1 || spec.Colors + spec.Empties > PuzzleState.MaxBottles || spec.Colors > PuzzleState.MaxColors)
            {
                throw new ArgumentException($"no level can have {spec}");
            }

            var random = new Pcg32(seed);
            for (int attempt = 1; attempt <= maxTries; attempt++)
            {
                PuzzleState state = Deal(spec, random);
                if (state == null)
                {
                    continue;
                }

                var solver = new Solver(state, budget);
                if (solver.Run() == SolveStatus.Solved)
                {
                    return new GeneratedLevel(state, attempt, solver.Explored, solver.Solution.Count);
                }
            }

            throw new InvalidOperationException($"no solvable level with {spec} from seed {seed} in {maxTries} tries");
        }

        public static PuzzleState Deal(LevelSpec spec, IRandom random)
        {
            int filled = spec.Colors;
            int bottles = filled + spec.Empties;
            var cells = new List<int>(filled * spec.Capacity);
            for (int c = 0; c < spec.Colors; c++)
            {
                for (int k = 0; k < spec.Capacity; k++)
                {
                    cells.Add(c);
                }
            }

            ShuffleList(cells, random);
            var state = PuzzleState.Empty(bottles, spec.Capacity);
            for (int b = 0; b < bottles; b++)
            {
                state.SetCapacity(b, spec.Capacity);
            }

            for (int b = 0; b < filled; b++)
            {
                int run = 0;
                for (int k = 0; k < spec.Capacity; k++)
                {
                    int color = cells[b * spec.Capacity + k];
                    run = k > 0 && state.ColorAt(b, k - 1) == color ? run + 1 : 1;
                    if (run > spec.MaxRun)
                    {
                        return null;
                    }

                    state.Push(b, color);
                }

                if (state.IsComplete(b))
                {
                    return null;
                }
            }

            if (!Hide(state, filled, spec, random) || !Close(state, filled, spec, random))
            {
                return null;
            }

            return state;
        }

        private static bool Hide(PuzzleState state, int filled, LevelSpec spec, IRandom random)
        {
            var places = new List<(int Bottle, int Index)>();
            for (int b = 0; b < filled; b++)
            {
                for (int i = 0; i < spec.Capacity - 1; i++)
                {
                    places.Add((b, i));
                }
            }

            if (spec.Hidden > places.Count)
            {
                return false;
            }

            ShuffleList(places, random);
            for (int h = 0; h < spec.Hidden; h++)
            {
                state.SetHidden(places[h].Bottle, places[h].Index, true);
            }

            return true;
        }

        private static bool Close(PuzzleState state, int filled, LevelSpec spec, IRandom random)
        {
            if (spec.Lids == 0)
            {
                return true;
            }

            var order = new List<int>();
            for (int b = 0; b < filled; b++)
            {
                order.Add(b);
            }

            ShuffleList(order, random);
            int placed = 0;
            foreach (int b in order)
            {
                if (placed == spec.Lids)
                {
                    break;
                }

                var options = new List<int>();
                for (int c = 0; c < spec.Colors; c++)
                {
                    bool holds = false;
                    for (int i = 0; i < state.Size(b); i++)
                    {
                        holds |= state.ColorAt(b, i) == c;
                    }

                    if (!holds)
                    {
                        options.Add(c);
                    }
                }

                if (options.Count == 0)
                {
                    continue;
                }

                state.SetLid(b, options[random.Range(0, options.Count)], false);
                placed++;
            }

            return placed == spec.Lids;
        }

        public static GeneratedLevel GeneratePalette(PaletteSpec spec, ulong seed, int budget, int maxTries = 300)
        {
            var random = new Pcg32(seed);
            for (int attempt = 1; attempt <= maxTries; attempt++)
            {
                PuzzleState state = DealPalette(spec, random);
                if (state == null)
                {
                    continue;
                }

                var solver = new Solver(state, budget);
                if (solver.Run() == SolveStatus.Solved)
                {
                    return new GeneratedLevel(state, attempt, solver.Explored, solver.Solution.Count);
                }
            }

            throw new InvalidOperationException($"no solvable Palette level with {spec} from seed {seed} in {maxTries} tries");
        }

        public static PuzzleState DealPalette(PaletteSpec spec, IRandom random)
        {
            var cells = new List<int>();
            foreach (int keep in spec.Keep)
            {
                for (int k = 0; k < spec.Capacity; k++)
                {
                    cells.Add(keep);
                }
            }

            foreach (int make in spec.Make)
            {
                (int a, int b) = Ingredients(make);
                for (int k = 0; k < spec.Capacity / 2; k++)
                {
                    cells.Add(a);
                    cells.Add(b);
                }
            }

            ShuffleList(cells, random);
            int filled = cells.Count / spec.Capacity;
            int bottles = filled + spec.Empties + 1;
            var state = PuzzleState.Empty(bottles, spec.Capacity);
            for (int b = 0; b < bottles; b++)
            {
                state.SetCapacity(b, b == bottles - 1 ? PuzzleState.MixerCapacity : spec.Capacity);
            }

            state.SetMixer(bottles - 1, true);
            foreach (int make in spec.Make)
            {
                state.SetMixBudget(make, state.MixBudget(make) + spec.Capacity);
            }

            for (int b = 0; b < filled; b++)
            {
                int run = 0;
                for (int k = 0; k < spec.Capacity; k++)
                {
                    int color = cells[b * spec.Capacity + k];
                    run = k > 0 && state.ColorAt(b, k - 1) == color ? run + 1 : 1;
                    if (run > spec.MaxRun)
                    {
                        return null;
                    }

                    state.Push(b, color);
                }

                if (state.IsComplete(b))
                {
                    return null;
                }
            }

            return state;
        }

        public static GeneratedLevel GenerateOrder(OrderSpec spec, ulong seed, int budget, int maxTries = 300)
        {
            var random = new Pcg32(seed);
            for (int attempt = 1; attempt <= maxTries; attempt++)
            {
                PuzzleState state = DealOrder(spec, random);
                if (state == null)
                {
                    continue;
                }

                var solver = new Solver(state, budget);
                if (solver.Run() == SolveStatus.Solved)
                {
                    return new GeneratedLevel(state, attempt, solver.Explored, solver.Solution.Count);
                }
            }

            throw new InvalidOperationException($"no solvable order with {spec} from seed {seed} in {maxTries} tries");
        }

        public static PuzzleState DealOrder(OrderSpec spec, IRandom random)
        {
            var cells = new List<int>();
            foreach (int[] recipe in spec.Recipes)
            {
                int mixes = 0;
                foreach (int color in recipe)
                {
                    if (PuzzleState.IsPrimary(color))
                    {
                        cells.Add(color);
                    }
                    else
                    {
                        mixes++;
                        if (mixes % 2 == 1)
                        {
                            (int a, int b) = Ingredients(color);
                            cells.Add(a);
                            cells.Add(b);
                        }
                    }
                }
            }

            cells.AddRange(spec.Noise);
            while (cells.Count % spec.Capacity != 0)
            {
                cells.Add(spec.Noise.Length > 0 ? spec.Noise[random.Range(0, spec.Noise.Length)] : PuzzleState.Red);
            }

            ShuffleList(cells, random);
            int filled = cells.Count / spec.Capacity;
            int cauldron = spec.NeedsCauldron ? 1 : 0;
            int bottles = filled + spec.Empties + cauldron + spec.Recipes.Count;
            var state = PuzzleState.Empty(bottles, spec.Capacity);
            for (int b = 0; b < filled + spec.Empties; b++)
            {
                state.SetCapacity(b, spec.Capacity);
            }

            if (cauldron == 1)
            {
                state.SetCapacity(filled + spec.Empties, PuzzleState.MixerCapacity);
                state.SetMixer(filled + spec.Empties, true);
            }

            for (int v = 0; v < spec.Recipes.Count; v++)
            {
                state.SetRecipe(filled + spec.Empties + cauldron + v, spec.Recipes[v]);
            }

            for (int b = 0; b < filled; b++)
            {
                int run = 0;
                for (int k = 0; k < spec.Capacity; k++)
                {
                    int color = cells[b * spec.Capacity + k];
                    run = k > 0 && state.ColorAt(b, k - 1) == color ? run + 1 : 1;
                    if (run > spec.MaxRun)
                    {
                        return null;
                    }

                    state.Push(b, color);
                }

                if (state.IsComplete(b))
                {
                    return null;
                }
            }

            return state;
        }

        public static (int A, int B) Ingredients(int mix)
        {
            switch (mix)
            {
                case PuzzleState.Green:
                    return (PuzzleState.Yellow, PuzzleState.Blue);
                case PuzzleState.Purple:
                    return (PuzzleState.Red, PuzzleState.Blue);
                case PuzzleState.Orange:
                    return (PuzzleState.Red, PuzzleState.Yellow);
                default:
                    throw new ArgumentException($"{mix} is not a mix");
            }
        }

        public static PuzzleState Reshuffle(PuzzleState state, IRandom random, int budget, int tries)
        {
            var places = new List<(int Bottle, int Index)>();
            var colors = new List<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                if (state.IsComplete(b))
                {
                    continue;
                }

                for (int i = 0; i < state.Size(b); i++)
                {
                    places.Add((b, i));
                    colors.Add(state.ColorAt(b, i));
                }
            }

            for (int t = 0; t < tries; t++)
            {
                ShuffleList(colors, random);
                PuzzleState next = state.Clone();
                for (int p = 0; p < places.Count; p++)
                {
                    next.SetColor(places[p].Bottle, places[p].Index, colors[p]);
                }

                bool corked = false;
                for (int b = 0; b < next.BottleCount; b++)
                {
                    corked |= !state.IsComplete(b) && next.IsComplete(b);
                }

                if (corked || next.Equals(state) || !next.HasAnyMove())
                {
                    continue;
                }

                if (Solver.Solve(next, budget) == SolveStatus.Solved)
                {
                    return next;
                }
            }

            return null;
        }

        public static void ShuffleList<T>(IList<T> list, IRandom random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Range(0, i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }
    }
}
