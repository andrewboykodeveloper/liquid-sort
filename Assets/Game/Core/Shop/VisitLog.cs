using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public sealed class VisitLog
    {
        public const string Key = "visits-seen";
        public const int Version = 1;
        private const string Header = "visits-seen ";

        private readonly LessonSave _save;
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);

        public VisitLog(ISaveStorage storage)
        {
            _save = new LessonSave(storage, Key);
            Loaded = _save.Load(ProblemOf, out string text);
            if (text != null)
            {
                Read(text, _seen);
            }
        }

        public LessonLoad Loaded { get; }

        public bool Seen(VisitMark mark, string orderId, int revision)
        {
            return _seen.Contains(Line(mark, orderId, revision));
        }

        public bool Mark(VisitMark mark, string orderId, int revision)
        {
            if (!_seen.Add(Line(mark, orderId, revision)))
            {
                return false;
            }

            var lines = new List<string>(_seen);
            lines.Sort(StringComparer.Ordinal);
            var text = new StringBuilder();
            text.Append(Header).Append(Version.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (string line in lines)
            {
                text.Append(line).Append('\n');
            }

            _save.Persist(text.ToString());
            return true;
        }

        public static string ProblemOf(string text)
        {
            return Read(text, new HashSet<string>(StringComparer.Ordinal));
        }

        private static string Line(VisitMark mark, string orderId, int revision)
        {
            return (mark == VisitMark.Request ? "request " : "handover ") + orderId + " r" + revision.ToString(CultureInfo.InvariantCulture);
        }

        private static string Read(string text, HashSet<string> into)
        {
            into.Clear();
            string[] lines = text.Replace("\r", "").Split('\n');
            if (lines.Length == 0 || !lines[0].StartsWith(Header, StringComparison.Ordinal))
            {
                return "no visits-seen header";
            }

            if (lines[0].Substring(Header.Length) != Version.ToString(CultureInfo.InvariantCulture))
            {
                return "visits of another version: " + lines[0];
            }

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0)
                {
                    continue;
                }

                string[] parts = line.Split(' ');
                if (parts.Length != 3 || (parts[0] != "request" && parts[0] != "handover") || parts[1].Length == 0 || parts[2].Length < 2 || parts[2][0] != 'r')
                {
                    return "a line the visits cannot read: " + line;
                }

                into.Add(line);
            }

            return null;
        }
    }
}
