using System.Collections.Generic;
using UnityEngine;

namespace LiquidSort.Unity
{
    public sealed class MadeArt
    {
        private readonly List<Object> _made = new List<Object>();

        public T Keep<T>(T made) where T : Object
        {
            if (made != null)
            {
                _made.Add(made);
            }

            return made;
        }

        public void DestroyAll()
        {
            foreach (Object made in _made)
            {
                if (made is Sprite sprite && sprite != null)
                {
                    Object.Destroy(sprite.texture);
                }

                Object.Destroy(made);
            }

            _made.Clear();
        }
    }
}
