using System;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum LessonLoad
    {
        Nothing,
        Save,
        Backup,
        Broken,
    }

    public sealed class LessonSave
    {
        private readonly ISaveStorage _storage;
        private string _pending;
        private string _written;
        private string _damaged;
        private string _damagedBackup;

        public LessonSave(ISaveStorage storage, string key)
        {
            _storage = storage;
            Key = key;
            BackupKey = key + "-backup";
            DamagedKey = key + "-damaged";
            BackupDamagedKey = BackupKey + "-damaged";
        }

        public string Key { get; }

        public string BackupKey { get; }

        public string DamagedKey { get; }

        public string BackupDamagedKey { get; }

        public bool Failed => _pending != null;

        public string Problem { get; private set; }

        public string BackupProblem { get; private set; }

        public string LoadProblem { get; private set; }

        public string Written => _written;

        public string Damaged => _damaged;

        public string DamagedBackup => _damagedBackup;

        public void Persist(string text)
        {
            if (_pending != null)
            {
                _pending = text;
                return;
            }

            Write(text);
        }

        public bool Retry()
        {
            return _pending == null || Write(_pending);
        }

        public LessonLoad Load(Func<string, string> problemOf, out string text)
        {
            Found primary = TryRead(Key, problemOf, out string first, out string firstProblem);
            if (primary == Found.Usable)
            {
                text = first;
                _written = first;
                return LessonLoad.Save;
            }

            Found backup = TryRead(BackupKey, problemOf, out string second, out string secondProblem);
            if (primary == Found.Nothing && backup == Found.Nothing)
            {
                text = null;
                return LessonLoad.Nothing;
            }

            _damaged = first;
            string saveSays = primary == Found.Nothing ? "is missing" : "could not be used: " + firstProblem;
            if (backup == Found.Usable)
            {
                text = second;
                LoadProblem = "the save " + saveSays + "; its backup is used";
                return LessonLoad.Backup;
            }

            _damagedBackup = second;
            text = null;
            LoadProblem = "the save " + saveSays + "; the backup " + (backup == Found.Nothing ? "is missing" : "could not be used: " + secondProblem);
            return LessonLoad.Broken;
        }

        private Found TryRead(string key, Func<string, string> problemOf, out string text, out string problem)
        {
            try
            {
                text = _storage.Read(key);
            }
            catch (Exception e)
            {
                text = null;
                problem = "it could not be read: " + e.Message;
                return Found.Broken;
            }

            if (text == null)
            {
                problem = null;
                return Found.Nothing;
            }

            problem = problemOf(text);
            return problem == null ? Found.Usable : Found.Broken;
        }

        private bool Write(string text)
        {
            try
            {
                if (_damaged != null)
                {
                    _storage.Write(DamagedKey, _damaged);
                    _damaged = null;
                }

                if (_damagedBackup != null)
                {
                    _storage.Write(BackupDamagedKey, _damagedBackup);
                    _damagedBackup = null;
                }

                _storage.Write(Key, text);
            }
            catch (Exception e)
            {
                _pending = text;
                Problem = e.Message;
                return false;
            }

            _pending = null;
            Problem = null;
            _written = text;

            try
            {
                _storage.Write(BackupKey, text);
            }
            catch (Exception e)
            {
                BackupProblem = e.Message;
            }

            return true;
        }

        private enum Found
        {
            Nothing,
            Usable,
            Broken,
        }
    }
}
