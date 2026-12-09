using System;
using System.IO;
using UnityEngine;

namespace Game.Ads
{
    public interface IAdDemoStore
    {
        string Read(string name);

        bool Write(string name, string text);
    }

    public sealed class FileAdDemoStore : IAdDemoStore
    {
        private readonly string _folder;

        public FileAdDemoStore(string folder)
        {
            _folder = folder;
        }

        public string Read(string name)
        {
            string path = Path.Combine(_folder, name);
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("AdDemo: " + name + " could not be read (" + e.GetType().Name + ")");
                return null;
            }
        }

        public bool Write(string name, string text)
        {
            string path = Path.Combine(_folder, name);
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(_folder);
                File.WriteAllText(temporary, text);
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("AdDemo: " + name + " could not be written (" + e.GetType().Name + ")");
                return false;
            }
        }
    }
}
