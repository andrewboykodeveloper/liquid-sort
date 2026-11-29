using System;
using System.Collections.Generic;
using LiquidSort.Foundation.Ports;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class Wiring
    {
        private readonly VisualElement _root;
        private readonly IAudio _audio;
        private readonly List<(Button Button, Action Handler)> _wired = new List<(Button, Action)>();

        public Wiring(VisualElement root, IAudio audio)
        {
            _root = root;
            _audio = audio;
        }

        public void Click(string name, Action action)
        {
            Wired(_root.Q<Button>(name), () =>
            {
                _audio.Play(Sounds.Click);
                action();
            });
        }

        public void Wired(Button button, Action handler)
        {
            button.clicked += handler;
            _wired.Add((button, handler));
        }

        public void Unwire()
        {
            foreach ((Button button, Action handler) in _wired)
            {
                button.clicked -= handler;
            }

            _wired.Clear();
        }
    }
}
