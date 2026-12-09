using System;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum PrivacyChoice
    {
        Unknown,
        Allow,
        Deny,
    }

    public readonly struct PrivacyChanged
    {
        public PrivacyChanged(PrivacyChoice choice)
        {
            Choice = choice;
        }

        public PrivacyChoice Choice { get; }
    }

    public sealed class PrivacyService
    {
        public const string Key = "privacy-choice";

        private const string AllowText = "allow";
        private const string DenyText = "deny";

        private readonly ISaveStorage _storage;

        public PrivacyService(ISaveStorage storage)
        {
            _storage = storage;
            Choice = Read();
        }

        public event Action<PrivacyChanged> PrivacyChanged;

        public PrivacyChoice Choice { get; private set; }

        public bool Allowed => Choice == PrivacyChoice.Allow;

        public string Problem { get; private set; }

        public void Choose(PrivacyChoice choice)
        {
            if (choice == PrivacyChoice.Unknown || choice == Choice)
            {
                return;
            }

            Choice = choice;
            try
            {
                _storage.Write(Key, choice == PrivacyChoice.Allow ? AllowText : DenyText);
                Problem = null;
            }
            catch (Exception e)
            {
                Problem = e.Message;
            }

            PrivacyChanged?.Invoke(new PrivacyChanged(choice));
        }

        private PrivacyChoice Read()
        {
            string text;
            try
            {
                text = _storage.Read(Key);
            }
            catch (Exception e)
            {
                Problem = e.Message;
                return PrivacyChoice.Unknown;
            }

            switch (text?.Trim())
            {
                case AllowText:
                    return PrivacyChoice.Allow;
                case DenyText:
                    return PrivacyChoice.Deny;
                default:
                    return PrivacyChoice.Unknown;
            }
        }
    }
}
