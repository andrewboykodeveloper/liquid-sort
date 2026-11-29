using System.Collections.Generic;

namespace LiquidSort.Core
{
    public readonly struct MixRecipe
    {
        public MixRecipe(int first, int second, int result)
        {
            First = first;
            Second = second;
            Result = result;
        }

        public int First { get; }

        public int Second { get; }

        public int Result { get; }
    }

    public readonly struct MixPreview
    {
        public MixPreview(MixRecipe recipe, int portions)
        {
            Recipe = recipe;
            Portions = portions;
        }

        public MixRecipe Recipe { get; }

        public int Portions { get; }
    }

    public static class MixTable
    {
        public const int PortionsIn = 1;

        public static int PortionsOut => PuzzleState.MixerCapacity;

        public static bool TryPreview(PuzzleState state, int from, int to, out MixPreview preview)
        {
            preview = default;
            if (from < 0 || to < 0 || from == to || from >= state.BottleCount || to >= state.BottleCount || !state.IsMixer(to) || !state.CanPour(from, to))
            {
                return false;
            }

            PuzzleState copy = state.Clone();
            PourResult pour = copy.Pour(from, to);
            if (!pour.Accepted || pour.MixedColor < 0)
            {
                return false;
            }

            int portions = 0;
            for (int i = 0; i < copy.Size(to); i++)
            {
                if (copy.ColorAt(to, i) == pour.MixedColor)
                {
                    portions++;
                }
            }

            foreach (MixRecipe recipe in Recipes)
            {
                if (recipe.Result == pour.MixedColor)
                {
                    preview = new MixPreview(recipe, portions);
                    return true;
                }
            }

            return false;
        }

        public static IReadOnlyList<MixRecipe> Recipes
        {
            get
            {
                int[] primaries = new[] { PuzzleState.Red, PuzzleState.Blue, PuzzleState.Yellow };
                var recipes = new List<MixRecipe>();
                for (int i = 0; i < primaries.Length; i++)
                {
                    for (int j = i + 1; j < primaries.Length; j++)
                    {
                        recipes.Add(new MixRecipe(primaries[i], primaries[j], PuzzleState.Mix(primaries[i], primaries[j])));
                    }
                }

                return recipes;
            }
        }
    }
}
