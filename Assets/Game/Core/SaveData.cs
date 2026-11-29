using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LiquidSort.Core
{
    public sealed class SaveData
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
        private readonly List<string> _history = new List<string>();

        public static string Write(GameModel model, int[] stock, IEnumerable<TipKind> tipsSeen)
        {
            var text = new StringBuilder();
            void Line(string key, object value)
            {
                text.Append(key).Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n');
            }

            Line("level", model.LevelNumber);
            Line("orders.level", model.OrdersNumber);
            Line("coins", model.Coins);
            Line("wins", model.Wins);
            Line("losses", model.Losses);
            Line("stock.undo", stock[(int)Helper.Undo]);
            Line("stock.shuffle", stock[(int)Helper.Shuffle]);
            Line("stock.add", stock[(int)Helper.AddBottle]);
            Line("sound", model.Preferences.Sound ? 1 : 0);
            Line("symbols", model.Preferences.Symbols ? 1 : 0);
            Line("short", model.Preferences.ShortMotion ? 1 : 0);
            Line("language", model.Preferences.Language);
            var tips = new List<string>();
            foreach (TipKind tip in tipsSeen)
            {
                tips.Add(tip.ToString());
            }

            tips.Sort(StringComparer.Ordinal);
            Line("tips", string.Join(" ", tips));

            Puzzle puzzle = model.Puzzle;
            if (puzzle != null && model.Phase != GamePhase.Won)
            {
                int capacity = puzzle.Level.Capacity;
                Line("attempt.mode", puzzle.Level.Mode == GameMode.Orders ? "orders" : "main");
                Line("attempt.level", puzzle.Level.Number);
                Line("attempt.id", puzzle.Level.Id);
                Line("attempt.revision", puzzle.Level.Revision);
                Line("attempt.start", puzzle.Start.Encode(capacity));
                Line("attempt.state", puzzle.State.Encode(capacity));
                Line("attempt.moves", puzzle.Moves);
                Line("attempt.added", puzzle.BottleAdded ? 1 : 0);
                foreach (PuzzleState past in puzzle.History)
                {
                    Line("attempt.history", past.Encode(capacity));
                }
            }

            return text.ToString();
        }

        public static string Seeded(int level, int coins, int stock)
        {
            var text = new StringBuilder();
            text.Append("level=").Append(level.ToString(CultureInfo.InvariantCulture)).Append('\n');
            text.Append("coins=").Append(coins.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (string key in new[] { "stock.undo", "stock.shuffle", "stock.add" })
            {
                text.Append(key).Append('=').Append(stock.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }

            return text.ToString();
        }

        public static SaveData Read(string text)
        {
            var data = new SaveData();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0)
                {
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq < 1)
                {
                    throw new FormatException($"a save line is key=value: '{line}'");
                }

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                if (key == "attempt.history")
                {
                    data._history.Add(value);
                }
                else
                {
                    data._values[key] = value;
                }
            }

            return data;
        }

        public int Int(string key, int fallback)
        {
            return _values.TryGetValue(key, out string value) ? int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture) : fallback;
        }

        public string Text(string key, string fallback)
        {
            return _values.TryGetValue(key, out string value) ? value : fallback;
        }

        public static Puzzle ReadAttempt(SaveData data, LevelInfo level)
        {
            if (data.Int("attempt.level", 0) != level.Number || data.Text("attempt.id", "") != level.Id || data.Int("attempt.revision", 0) != level.Revision)
            {
                return null;
            }

            var start = PuzzleState.Decode(data.Text("attempt.start", ""), level.Capacity);
            var state = PuzzleState.Decode(data.Text("attempt.state", ""), level.Capacity);
            var history = new List<PuzzleState>();
            foreach (string past in data._history)
            {
                history.Add(PuzzleState.Decode(past, level.Capacity));
            }

            if (!state.ColorsFollowFrom(start) || history.Exists(h => !h.ColorsFollowFrom(start)))
            {
                throw new FormatException("the saved attempt does not hold the colors of its start");
            }

            return Puzzle.Restore(level, start, state, history, data.Int("attempt.moves", 0), data.Int("attempt.added", 0) == 1);
        }
    }
}
