namespace LiquidSort.Core
{
    public static class Languages
    {
        public const string Russian = "ru";
        public const string English = "en";

        public static string Pick(string chosen, string asked, bool deviceRussian)
        {
            if (!string.IsNullOrEmpty(chosen))
            {
                return chosen;
            }

            if (!string.IsNullOrEmpty(asked))
            {
                return asked;
            }

            return deviceRussian ? Russian : English;
        }

        public static string Other(string language)
        {
            return language == Russian ? English : Russian;
        }
    }
}
