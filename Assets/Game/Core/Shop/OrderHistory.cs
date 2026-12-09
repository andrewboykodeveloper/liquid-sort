using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public sealed class OrderHistory
    {
        public const string Key = "order-history";
        public const int Version = 1;
        private const string Header = "order-history ";
        private const string NoScore = "-";

        private readonly LessonSave _save;
        private readonly List<OrderRecord> _records = new List<OrderRecord>();

        public OrderHistory(ISaveStorage storage)
        {
            _save = new LessonSave(storage, Key);
            Loaded = _save.Load(ProblemOf, out string text);
            if (text != null)
            {
                Read(text, _records);
            }
        }

        public LessonLoad Loaded { get; }

        public string LoadProblem => _save.LoadProblem;

        public bool SaveFailed => _save.Failed;

        public string SaveProblem => _save.Problem;

        public IReadOnlyList<OrderRecord> Records => _records;

        public OrderRecord Find(string orderId, int revision)
        {
            foreach (OrderRecord record in _records)
            {
                if (record.Is(orderId, revision))
                {
                    return record;
                }
            }

            return null;
        }

        public HistoryWrite Record(string orderId, int revision, IReadOnlyList<int> stars)
        {
            var record = new OrderRecord(orderId, revision, stars);
            OrderRecord kept = Find(orderId, revision);
            if (kept != null && (!record.Rated || record.Total <= kept.Total))
            {
                return HistoryWrite.Unchanged;
            }

            var noScore = new int[0];
            var put = record.Rated ? record : new OrderRecord(orderId, revision, noScore);
            if (kept != null)
            {
                _records[_records.IndexOf(kept)] = put;
            }
            else
            {
                _records.Add(put);
            }

            _save.Persist(Write(_records));
            return _save.Failed ? HistoryWrite.Failed : HistoryWrite.Written;
        }

        public bool Retry()
        {
            return _save.Retry();
        }

        public static string Write(IReadOnlyList<OrderRecord> records)
        {
            var text = new StringBuilder();
            text.Append(Header).Append(Version.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (OrderRecord record in records)
            {
                text.Append(record.OrderId).Append(' ').Append('r').Append(record.Revision.ToString(CultureInfo.InvariantCulture)).Append(' ');
                if (record.Rated)
                {
                    for (int i = 0; i < record.Stars.Count; i++)
                    {
                        text.Append(i == 0 ? "" : ",").Append(record.Stars[i].ToString(CultureInfo.InvariantCulture));
                    }
                }
                else
                {
                    text.Append(NoScore);
                }

                text.Append('\n');
            }

            return text.ToString();
        }

        public static string ProblemOf(string text)
        {
            var records = new List<OrderRecord>();
            return Read(text, records);
        }

        private static string Read(string text, List<OrderRecord> into)
        {
            into.Clear();
            string[] lines = text.Replace("\r", "").Split('\n');
            if (lines.Length == 0 || !lines[0].StartsWith(Header, StringComparison.Ordinal))
            {
                return "no order-history header";
            }

            if (!int.TryParse(lines[0].Substring(Header.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int version) || version != Version)
            {
                return "an order history of another version: " + lines[0];
            }

            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0)
                {
                    continue;
                }

                string[] parts = lines[i].Split(' ');
                if (parts.Length != 3 || parts[0].Length == 0 || parts[1].Length < 2 || parts[1][0] != 'r'
                    || !int.TryParse(parts[1].Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out int revision))
                {
                    return "a line the history cannot read: " + lines[i];
                }

                var stars = new List<int>();
                if (parts[2] != NoScore)
                {
                    foreach (string s in parts[2].Split(','))
                    {
                        if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int star) || star < 1 || star > PotionOrder.MaxStars)
                        {
                            return "stars the history cannot read: " + lines[i];
                        }

                        stars.Add(star);
                    }

                    if (stars.Count != PotionOrder.BatchCount)
                    {
                        return "not three brews' stars: " + lines[i];
                    }
                }

                into.Add(new OrderRecord(parts[0], revision, stars));
            }

            return null;
        }
    }
}
