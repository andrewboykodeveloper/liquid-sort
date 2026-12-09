using System;

namespace Game.Ads
{
    public enum AdChoice
    {
        Unknown,
        Allowed,
        Denied,
    }

    public sealed class AdConsent
    {
        private const string FileName = "ad-consent.txt";

        private readonly IAdDemoStore _store;

        public AdConsent(IAdDemoStore store)
        {
            _store = store;
            string text = store.Read(FileName)?.Trim();
            Choice = text == nameof(AdChoice.Allowed) ? AdChoice.Allowed : text == nameof(AdChoice.Denied) ? AdChoice.Denied : AdChoice.Unknown;
        }

        public event Action<AdChoice, AdChoice> Changed;

        public AdChoice Choice { get; private set; }

        public bool Allowed => Choice == AdChoice.Allowed;

        public bool Set(AdChoice choice)
        {
            if (choice == AdChoice.Unknown)
            {
                throw new ArgumentException("a choice is Allowed or Denied", nameof(choice));
            }

            if (choice == Choice)
            {
                return true;
            }

            if (!_store.Write(FileName, choice.ToString()))
            {
                return false;
            }

            AdChoice previous = Choice;
            Choice = choice;
            Changed?.Invoke(previous, choice);
            return true;
        }
    }
}
