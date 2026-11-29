using System;
using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation;

namespace LiquidSort.Core
{
    public enum LevelLabel
    {
        Normal,
        Hard,
        VeryHard,
    }

    public enum GameMode
    {
        Main,
        Orders,
    }

    public readonly struct Goal
    {
        public Goal(int color, int count)
        {
            Color = color;
            Count = count;
        }

        public int Color { get; }

        public int Count { get; }
    }

    public enum TipKind
    {
        None,
        Pour,
        Match,
        Refusal,
        Buffer,
        Undo,
        Helpers,
        Hidden,
        Lid,
        Corked,
        Mixer,
        Goal,
        Vial,
        Cauldron,
    }

    public sealed class LevelInfo
    {
        public LevelInfo(int number, string id, int revision, ulong seed, LevelLabel label, int capacity, TipKind tip, IReadOnlyList<Move> hint, string layout, GameMode mode = GameMode.Main, IReadOnlyList<Goal> goals = null, Visit visit = null)
        {
            Visit = visit;
            Mode = mode;
            Goals = goals ?? new List<Goal>();
            Number = number;
            Id = id;
            Revision = revision;
            Seed = seed;
            Label = label;
            Capacity = capacity;
            Tip = tip;
            Hint = hint;
            Layout = layout;
        }

        public int Number { get; }

        public GameMode Mode { get; }

        public IReadOnlyList<Goal> Goals { get; }

        public Visit Visit { get; }

        public string Id { get; }

        public int Revision { get; }

        public ulong Seed { get; }

        public LevelLabel Label { get; }

        public int Capacity { get; }

        public TipKind Tip { get; }

        public IReadOnlyList<Move> Hint { get; }

        public string Layout { get; }

        public PuzzleState CreateState()
        {
            var state = PuzzleState.Decode(Layout, Capacity);
            if (!state.MixesLimited)
            {
                foreach (Goal goal in Goals)
                {
                    state.SetMixBudget(goal.Color, state.MixBudget(goal.Color) + goal.Count);
                }
            }

            return state;
        }

        public static LevelLabel ParseLabel(string text)
        {
            switch (text)
            {
                case "normal":
                    return LevelLabel.Normal;
                case "hard":
                    return LevelLabel.Hard;
                case "very_hard":
                    return LevelLabel.VeryHard;
                default:
                    throw new FormatException($"no level label '{text}'");
            }
        }

        public static string LabelText(LevelLabel label)
        {
            return label == LevelLabel.Normal ? "normal" : label == LevelLabel.Hard ? "hard" : "very_hard";
        }

        public static TipKind ParseTip(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return TipKind.None;
            }

            foreach (TipKind tip in Enum.GetValues(typeof(TipKind)))
            {
                if (string.Equals(tip.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    return tip;
                }
            }

            throw new FormatException($"no tip '{text}'");
        }

        public static List<Move> ParseMoves(string text)
        {
            var moves = new List<Move>();
            foreach (string token in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int arrow = token.IndexOf('>');
                if (arrow < 1)
                {
                    throw new FormatException($"a move is from>to: '{token}'");
                }

                moves.Add(new Move(int.Parse(token.Substring(0, arrow), CultureInfo.InvariantCulture), int.Parse(token.Substring(arrow + 1), CultureInfo.InvariantCulture)));
            }

            return moves;
        }

        public static List<Goal> ParseGoals(string text)
        {
            var goals = new List<Goal>();
            foreach (string token in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (token.Length < 2 || !char.IsUpper(token[0]))
                {
                    throw new FormatException($"a goal is a color letter and a count: '{token}'");
                }

                goals.Add(new Goal(token[0] - 'A', int.Parse(token.Substring(1), CultureInfo.InvariantCulture)));
            }

            return goals;
        }

        public static string GoalsText(IEnumerable<Goal> goals)
        {
            return string.Join(" ", System.Linq.Enumerable.Select(goals, g => (char)('A' + g.Color) + g.Count.ToString(CultureInfo.InvariantCulture)));
        }

        public static string MovesText(IEnumerable<Move> moves)
        {
            return string.Join(" ", System.Linq.Enumerable.Select(moves, m => m.From.ToString(CultureInfo.InvariantCulture) + ">" + m.To.ToString(CultureInfo.InvariantCulture)));
        }
    }

    public sealed class Visit
    {
        public Visit(string visitor, string request, string potion, string thanks)
        {
            Visitor = visitor;
            Request = request;
            Potion = potion;
            Thanks = thanks;
        }

        public string Visitor { get; }

        public string Request { get; }

        public string Potion { get; }

        public string Thanks { get; }

        public IEnumerable<string> Keys => new[] { Visitor, Request, Potion, Thanks };

        public const string Stranger = "visitor_stranger";
        public const string StrangerRequest = "order_stranger_request";
        public const string StrangerPotion = "potion_stranger";
        public const string StrangerThanks = "order_stranger_thanks";
    }

    public sealed class LevelBook
    {
        public const string Header = "id,revision,seed,label,capacity,tip,hint,greedy,layout";
        public const string OrdersHeader = Header + ",visitor,request,potion,thanks";

        private readonly List<LevelInfo> _levels = new List<LevelInfo>();

        public LevelBook(string csv, GameMode mode = GameMode.Main)
        {
            Mode = mode;
            List<List<string>> rows = Csv.Parse(csv);
            string header = mode == GameMode.Orders ? OrdersHeader : Header;
            int columns = mode == GameMode.Orders ? 13 : 9;
            if (rows.Count == 0 || string.Join(",", rows[0]) != header)
            {
                throw new FormatException("a level book starts with " + header);
            }

            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r];
                if (row.Count == 1 && row[0].Length == 0)
                {
                    continue;
                }

                if (row.Count != columns)
                {
                    throw new FormatException($"level book row {r + 1} has {row.Count} columns, not {columns}");
                }

                var level = new LevelInfo(
                    _levels.Count + 1,
                    row[0],
                    int.Parse(row[1], CultureInfo.InvariantCulture),
                    ulong.Parse(row[2], CultureInfo.InvariantCulture),
                    LevelInfo.ParseLabel(row[3]),
                    int.Parse(row[4], CultureInfo.InvariantCulture),
                    LevelInfo.ParseTip(row[5]),
                    LevelInfo.ParseMoves(row[6]),
                    row[8],
                    mode,
                    null,
                    mode == GameMode.Orders ? new Visit(row[9], row[10], row[11], row[12]) : null);
                level.CreateState();
                _levels.Add(level);
            }
        }

        public int Count => _levels.Count;

        public GameMode Mode { get; }

        public LevelInfo Level(int number)
        {
            return _levels[number - 1];
        }

        public IReadOnlyList<LevelInfo> All => _levels;
    }
}
