using System;
using System.Collections.Generic;
using System.IO;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LiquidSort.Foundation.Unity
{
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _folder;

        public FileSaveStorage(string folder = null)
        {
            _folder = folder ?? Path.Combine(Application.persistentDataPath, "saves");
        }

        public string Read(string key)
        {
            var path = PathOf(key);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public void Write(string key, string text)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                var path = PathOf(key);
                var temp = path + ".tmp";
                File.WriteAllText(temp, text);
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"FileSaveStorage: {key} could not be written: {e.Message}");
                throw;
            }
        }

        public void Delete(string key)
        {
            var path = PathOf(key);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private string PathOf(string key)
        {
            return Path.Combine(_folder, key + ".txt");
        }
    }

    public sealed class UnityAudio : IAudio
    {
        public const string VoicePrefix = "Voice/";

        private readonly GameObject _host;
        private readonly AudioSource _effects;
        private readonly AudioSource _music;
        private readonly ContentCatalog _content;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioSource _voice;
        private bool _muted;

        public UnityAudio(GameObject host)
        {
            _host = host;
            _effects = host.AddComponent<AudioSource>();
            _music = host.AddComponent<AudioSource>();
            _music.loop = true;
        }

        public UnityAudio(GameObject host, ContentCatalog content)
            : this(host)
        {
            _content = content != null
                ? content
                : throw new ArgumentNullException(nameof(content), "UnityAudio: no content catalog; the scene lost its reference to it");
        }

        public bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                _effects.mute = value;
                _music.mute = value;
                if (_voice != null)
                {
                    _voice.mute = value;
                }
            }
        }

        public void Play(string sound)
        {
            var clip = Clip(sound);
            if (clip == null)
            {
                return;
            }

            if (!sound.StartsWith(VoicePrefix, StringComparison.Ordinal))
            {
                _effects.PlayOneShot(clip);
                return;
            }

            if (_voice == null)
            {
                _voice = _host.AddComponent<AudioSource>();
                _voice.mute = _muted;
            }

            _voice.Stop();
            _voice.clip = clip;
            _voice.Play();
        }

        public void PlayMusic(string track)
        {
            if (string.IsNullOrEmpty(track))
            {
                _music.Stop();
                _music.clip = null;
                return;
            }

            var clip = Clip(track);
            if (clip != null && _music.clip != clip)
            {
                _music.clip = clip;
                _music.Play();
            }
        }

        private AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out var clip))
            {
                return clip;
            }

            if (_content != null)
            {
                clip = _content.Clip(name);
                if (clip == null)
                {
                    Debug.LogWarning($"no sound in the content catalog: {name}");
                }
            }
            else
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (clip == null)
                {
                    Debug.LogWarning($"no sound: Resources/Audio/{name}");
                }
            }

            _clips[name] = clip;
            return clip;
        }
    }

    public sealed class PointerInput : IInput
    {
        public bool TryGetPress(out float x, out float y)
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                var position = pointer.position.ReadValue();
                x = position.x;
                y = Screen.height - position.y;
                return true;
            }

            x = 0;
            y = 0;
            return false;
        }
    }

    public static class BackKey
    {
        public static bool WasPressedThisFrame()
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public sealed class ScriptedInput : IInput
    {
        private readonly Queue<Vector2> _presses = new Queue<Vector2>();

        public void Press(Vector2 pixel)
        {
            _presses.Enqueue(pixel);
        }

        public bool TryGetPress(out float x, out float y)
        {
            if (_presses.Count == 0)
            {
                x = 0;
                y = 0;
                return false;
            }

            var pixel = _presses.Dequeue();
            x = pixel.x;
            y = pixel.y;
            return true;
        }
    }

    public static class CommandLine
    {
        public static string Value(string name, string fallback = null)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }
    }

    public sealed class GameTicker
    {
        private readonly FixedStepTicker _ticker;
        private readonly Action<float> _step;

        public GameTicker(float stepSeconds, Action<float> step)
        {
            _ticker = new FixedStepTicker(stepSeconds);
            _step = step;
        }

        public float Fraction => (float)_ticker.Fraction;

        public void Update()
        {
            _ticker.Advance(Time.deltaTime, _step);
        }
    }
}
