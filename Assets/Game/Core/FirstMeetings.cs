using System;
using System.Collections.Generic;
using System.Text;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum Meeting
    {
        Hints,

        UnneededMix,

        TwoMixes,

        DeadEnd,

        RecipeChecks,

        Spell,

        Fog,

        Seal,
    }

    public sealed class FirstMeetings
    {
        public const string Key = "first-meetings";

        private static readonly string[] Names = { "hints", "unneeded-mix", "two-mixes", "dead-end", "recipe-checks", "spell", "fog", "seal" };

        private readonly ISaveStorage _storage;
        private readonly HashSet<Meeting> _met = new HashSet<Meeting>();

        public FirstMeetings(ISaveStorage storage)
        {
            _storage = storage;
            try
            {
                Decode(_storage?.Read(Key), _met);
            }
            catch (Exception)
            {
                _met.Clear();
            }
        }

        public bool Met(Meeting meeting)
        {
            return _met.Contains(meeting);
        }

        public bool Meet(Meeting meeting)
        {
            if (!_met.Add(meeting))
            {
                return false;
            }

            try
            {
                _storage?.Write(Key, Encode(_met));
            }
            catch (Exception)
            {
            }

            return true;
        }

        public static string Encode(ICollection<Meeting> met)
        {
            var text = new StringBuilder();
            for (int i = 0; i < Names.Length; i++)
            {
                if (met.Contains((Meeting)i))
                {
                    text.Append(text.Length > 0 ? "," : string.Empty).Append(Names[i]);
                }
            }

            return text.ToString();
        }

        public static void Decode(string text, ISet<Meeting> met)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (string part in text.Split(','))
            {
                string name = part.Trim();
                int index = Array.IndexOf(Names, name);
                if (index >= 0)
                {
                    met.Add((Meeting)index);
                }
            }
        }
    }
}
