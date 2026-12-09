using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Ads
{
    public enum GrantResult
    {
        Granted,
        AlreadyGranted,
        NotWritten,
    }

    public sealed class RewardLedger
    {
        private const string FileName = "test-credits.txt";

        private readonly IAdDemoStore _store;

        private readonly List<string> _grants = new List<string>();

        public RewardLedger(IAdDemoStore store)
        {
            _store = store;
            string text = store.Read(FileName);
            if (text != null)
            {
                _grants.AddRange(text.Split('\n').Select(l => l.Trim()).Where(l => l.Split(' ').Length == 2));
            }
        }

        public int Credits => _grants.Count;

        public int CreditsFor(string order)
        {
            return _grants.Count(g => g.Split(' ')[1] == order);
        }

        public bool Granted(string attempt)
        {
            return _grants.Any(g => g.Split(' ')[0] == attempt);
        }

        public GrantResult Grant(string attempt, string order)
        {
            if (attempt.Contains(" ") || order.Contains(" "))
            {
                throw new ArgumentException("an attempt or an order has no spaces");
            }

            if (Granted(attempt))
            {
                return GrantResult.AlreadyGranted;
            }

            string line = attempt + " " + order;
            if (!_store.Write(FileName, string.Join("\n", _grants.Append(line))))
            {
                return GrantResult.NotWritten;
            }

            _grants.Add(line);
            return GrantResult.Granted;
        }
    }
}
