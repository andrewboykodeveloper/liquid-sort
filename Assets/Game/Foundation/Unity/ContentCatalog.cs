using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiquidSort.Foundation.Unity
{
    public sealed class ContentCatalog : ScriptableObject
    {
        public const string AssetPath = "Assets/Game/Content/Catalog.asset";

        [SerializeField] private List<SpriteEntry> _sprites = new List<SpriteEntry>();
        [SerializeField] private List<ClipEntry> _clips = new List<ClipEntry>();

        public Sprite Sprite(string name)
        {
            foreach (SpriteEntry entry in _sprites)
            {
                if (entry.Name == name)
                {
                    return entry.Value != null ? entry.Value : null;
                }
            }

            return null;
        }

        public AudioClip Clip(string name)
        {
            foreach (ClipEntry entry in _clips)
            {
                if (entry.Name == name)
                {
                    return entry.Value != null ? entry.Value : null;
                }
            }

            return null;
        }

        [Serializable]
        private sealed class SpriteEntry
        {
            [SerializeField] private string _name;
            [SerializeField] private Sprite _sprite;

            public string Name => _name;

            public Sprite Value => _sprite;
        }

        [Serializable]
        private sealed class ClipEntry
        {
            [SerializeField] private string _name;
            [SerializeField] private AudioClip _clip;

            public string Name => _name;

            public AudioClip Value => _clip;
        }
    }
}
