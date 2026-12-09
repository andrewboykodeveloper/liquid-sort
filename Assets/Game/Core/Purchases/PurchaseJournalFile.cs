using System;
using System.Globalization;
using System.IO;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    internal sealed class PurchaseJournalFile
    {
        public const int Version = 1;

        private const string Unusable = "the journal could not be used";
        private const string WriteFailed = "the journal could not be written";

        private readonly ISaveStorage _storage;
        private readonly SaveStore _save;
        private readonly string _key;
        private readonly string _profile;
        private readonly string _sku;
        private string _damaged;

        public PurchaseJournalFile(ISaveStorage storage, string key, string profile, string sku)
        {
            _storage = storage;
            _save = new SaveStore(storage, Version);
            _key = key;
            _profile = profile;
            _sku = sku;
        }

        public bool Frozen { get; private set; }

        public string LoadProblem { get; private set; }

        public string WriteProblem { get; private set; }

        public PurchaseJournal Load()
        {
            string raw = null;
            bool readable = true;
            try
            {
                raw = _storage.Read(_key);
            }
            catch (Exception e) when (IsStorageFailure(e))
            {
                readable = false;
            }

            string payload = _save.Load(_key);
            if (payload != null && PurchaseJournal.TryParse(payload, _profile, _sku, out PurchaseJournal journal))
            {
                return journal;
            }

            if (payload != null || _save.LastProblem != null)
            {
                LoadProblem = Unusable;
                Frozen = !readable || OfAnotherVersion(raw);
                _damaged = Frozen ? null : raw;
            }

            return PurchaseJournal.Empty();
        }

        public bool Write(PurchaseJournal journal)
        {
            if (Frozen)
            {
                WriteProblem = WriteFailed;
                return false;
            }

            if (_damaged != null)
            {
                try
                {
                    _storage.Write(_key + PurchaseRight.DamagedSuffix, _damaged);
                    _damaged = null;
                }
                catch (Exception e) when (IsStorageFailure(e))
                {
                    WriteProblem = WriteFailed;
                    return false;
                }
            }

            _save.Save(_key, journal.Text(_profile, _sku));
            WriteProblem = _save.LastProblem == null ? null : WriteFailed;
            return WriteProblem == null;
        }

        private static bool IsStorageFailure(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException;
        }

        private static bool OfAnotherVersion(string text)
        {
            int newline = text == null ? -1 : text.IndexOf('\n');
            return newline >= 2 && text[0] == 'v'
                && int.TryParse(text.Substring(1, newline - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int version)
                && version != Version;
        }
    }
}
