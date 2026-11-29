using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LiquidSort.Core
{
    public enum PotionPhase
    {
        Menu,
        Story,
        Lesson,
        Result,
    }

    public sealed class PotionSnapshot
    {
        public const int Version = 1;

        private static readonly string[] PhaseNames = { "menu", "story", "lesson", "result" };

        public PotionSnapshot(int schemaVersion, PotionPhase phase, int introCard, string levelId, int levelRevision, string layoutHash, string attemptId, string puzzle, bool completed, bool sound, int capacity)
        {
            SchemaVersion = schemaVersion;
            Phase = phase;
            IntroCard = introCard;
            LevelId = levelId;
            LevelRevision = levelRevision;
            LayoutHash = layoutHash;
            AttemptId = attemptId;
            Puzzle = puzzle;
            Completed = completed;
            Sound = sound;
            Capacity = capacity;
        }

        public int SchemaVersion { get; }

        public PotionPhase Phase { get; }

        public int IntroCard { get; }

        public string LevelId { get; }

        public int LevelRevision { get; }

        public string LayoutHash { get; }

        public string AttemptId { get; }

        public string Puzzle { get; }

        public bool Completed { get; }

        public bool Sound { get; }

        public int Capacity { get; }

        public static string PhaseName(PotionPhase phase)
        {
            return PhaseNames[(int)phase];
        }

        public static string Hash(string text)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var hex = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            }

            return hex.ToString();
        }

        public string ToJson()
        {
            return FlatJson.Write(new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>("schema_version", SchemaVersion),
                new KeyValuePair<string, object>("phase", PhaseName(Phase)),
                new KeyValuePair<string, object>("intro_card", IntroCard),
                new KeyValuePair<string, object>("level_id", LevelId),
                new KeyValuePair<string, object>("level_revision", LevelRevision),
                new KeyValuePair<string, object>("layout_hash", LayoutHash),
                new KeyValuePair<string, object>("attempt_id", AttemptId),
                new KeyValuePair<string, object>("puzzle_encoded", Puzzle),
                new KeyValuePair<string, object>("t00_completed", Completed),
                new KeyValuePair<string, object>("sound_preference", Sound),
                new KeyValuePair<string, object>("capacity", Capacity),
            });
        }

        public static PotionSnapshot Parse(string text)
        {
            Dictionary<string, object> fields = FlatJson.Read(text);
            string phaseName = Text(fields, "phase");
            int phase = Array.IndexOf(PhaseNames, phaseName);
            if (phase < 0)
            {
                throw new FormatException("phase is " + phaseName);
            }

            return new PotionSnapshot(
                Number(fields, "schema_version"),
                (PotionPhase)phase,
                Number(fields, "intro_card"),
                Text(fields, "level_id"),
                Number(fields, "level_revision"),
                Text(fields, "layout_hash"),
                Text(fields, "attempt_id"),
                Text(fields, "puzzle_encoded"),
                Flag(fields, "t00_completed"),
                Flag(fields, "sound_preference"),
                Number(fields, "capacity"));
        }

        private static object Field(Dictionary<string, object> fields, string key)
        {
            if (!fields.TryGetValue(key, out object value))
            {
                throw new FormatException("no " + key);
            }

            return value;
        }

        private static string Text(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is string text ? text : throw new FormatException(key + " is not text");
        }

        private static int Number(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is long number && number >= int.MinValue && number <= int.MaxValue ? (int)number : throw new FormatException(key + " is not a whole number");
        }

        private static bool Flag(Dictionary<string, object> fields, string key)
        {
            return Field(fields, key) is bool flag ? flag : throw new FormatException(key + " is not true or false");
        }
    }

    public static class FlatJson
    {
        public static string Write(IReadOnlyList<KeyValuePair<string, object>> fields)
        {
            var json = new StringBuilder("{\n");
            for (int i = 0; i < fields.Count; i++)
            {
                json.Append("  ");
                Quote(json, fields[i].Key);
                json.Append(": ");
                switch (fields[i].Value)
                {
                    case string text:
                        Quote(json, text);
                        break;
                    case bool flag:
                        json.Append(flag ? "true" : "false");
                        break;
                    case int number:
                        json.Append(number.ToString(CultureInfo.InvariantCulture));
                        break;
                    case long number:
                        json.Append(number.ToString(CultureInfo.InvariantCulture));
                        break;
                    default:
                        throw new ArgumentException("FlatJson writes text, whole numbers and true or false, not " + fields[i].Value?.GetType().Name);
                }

                json.Append(i + 1 < fields.Count ? ",\n" : "\n");
            }

            return json.Append("}\n").ToString();
        }

        public static Dictionary<string, object> Read(string text)
        {
            if (text == null)
            {
                throw new FormatException("no text");
            }

            var fields = new Dictionary<string, object>(StringComparer.Ordinal);
            int at = 0;
            Skip(text, ref at);
            Expect(text, ref at, '{');
            Skip(text, ref at);
            if (Peek(text, at) == '}')
            {
                at++;
            }
            else
            {
                while (true)
                {
                    Skip(text, ref at);
                    string key = ReadText(text, ref at);
                    Skip(text, ref at);
                    Expect(text, ref at, ':');
                    Skip(text, ref at);
                    object value = ReadValue(text, ref at);
                    if (fields.ContainsKey(key))
                    {
                        throw new FormatException("the key " + key + " twice");
                    }

                    fields[key] = value;
                    Skip(text, ref at);
                    char next = Peek(text, at);
                    at++;
                    if (next == '}')
                    {
                        break;
                    }

                    if (next != ',')
                    {
                        throw new FormatException("expected , or } at " + (at - 1).ToString(CultureInfo.InvariantCulture));
                    }
                }
            }

            Skip(text, ref at);
            if (at != text.Length)
            {
                throw new FormatException("text after the object at " + at.ToString(CultureInfo.InvariantCulture));
            }

            return fields;
        }

        private static object ReadValue(string text, ref int at)
        {
            char c = Peek(text, at);
            if (c == '"')
            {
                return ReadText(text, ref at);
            }

            if (Word(text, ref at, "true"))
            {
                return true;
            }

            if (Word(text, ref at, "false"))
            {
                return false;
            }

            if (c == '-' || (c >= '0' && c <= '9'))
            {
                int start = at;
                at++;
                while (at < text.Length && text[at] >= '0' && text[at] <= '9')
                {
                    at++;
                }

                if (!long.TryParse(text.Substring(start, at - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
                {
                    throw new FormatException("a number that is not whole at " + start.ToString(CultureInfo.InvariantCulture));
                }

                char after = Peek(text, at);
                if (after == '.' || after == 'e' || after == 'E')
                {
                    throw new FormatException("a number that is not whole at " + start.ToString(CultureInfo.InvariantCulture));
                }

                return number;
            }

            throw new FormatException("a value that is not text, a whole number or true or false at " + at.ToString(CultureInfo.InvariantCulture));
        }

        private static string ReadText(string text, ref int at)
        {
            Expect(text, ref at, '"');
            var value = new StringBuilder();
            while (true)
            {
                if (at >= text.Length)
                {
                    throw new FormatException("text that does not end");
                }

                char c = text[at++];
                if (c == '"')
                {
                    return value.ToString();
                }

                if (c < ' ')
                {
                    throw new FormatException("a control character in text");
                }

                if (c != '\\')
                {
                    value.Append(c);
                    continue;
                }

                if (at >= text.Length)
                {
                    throw new FormatException("text that does not end");
                }

                char e = text[at++];
                switch (e)
                {
                    case '"':
                    case '\\':
                    case '/':
                        value.Append(e);
                        break;
                    case 'b':
                        value.Append('\b');
                        break;
                    case 'f':
                        value.Append('\f');
                        break;
                    case 'n':
                        value.Append('\n');
                        break;
                    case 'r':
                        value.Append('\r');
                        break;
                    case 't':
                        value.Append('\t');
                        break;
                    case 'u':
                        if (at + 4 > text.Length || !int.TryParse(text.Substring(at, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code))
                        {
                            throw new FormatException("a broken \\u escape");
                        }

                        value.Append((char)code);
                        at += 4;
                        break;
                    default:
                        throw new FormatException("an unknown escape \\" + e);
                }
            }
        }

        private static void Quote(StringBuilder json, string text)
        {
            json.Append('"');
            foreach (char c in text)
            {
                switch (c)
                {
                    case '"':
                        json.Append("\\\"");
                        break;
                    case '\\':
                        json.Append("\\\\");
                        break;
                    case '\n':
                        json.Append("\\n");
                        break;
                    case '\r':
                        json.Append("\\r");
                        break;
                    case '\t':
                        json.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            json.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            json.Append(c);
                        }

                        break;
                }
            }

            json.Append('"');
        }

        private static bool Word(string text, ref int at, string word)
        {
            if (string.CompareOrdinal(text, at, word, 0, word.Length) != 0)
            {
                return false;
            }

            at += word.Length;
            return true;
        }

        private static char Peek(string text, int at)
        {
            return at < text.Length ? text[at] : '\0';
        }

        private static void Expect(string text, ref int at, char c)
        {
            if (Peek(text, at) != c)
            {
                throw new FormatException("expected " + c + " at " + at.ToString(CultureInfo.InvariantCulture));
            }

            at++;
        }

        private static void Skip(string text, ref int at)
        {
            while (at < text.Length && (text[at] == ' ' || text[at] == '\t' || text[at] == '\n' || text[at] == '\r'))
            {
                at++;
            }
        }
    }
}
