using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace LiquidSort.Foundation.Unity
{
    public sealed class ScreenHost
    {
        public const string ScreenClass = "screen";
        public const string DialogClass = "dialog";
        public const string HiddenClass = "hidden";
        public const string OpenClass = "open";

        private readonly Dictionary<string, VisualElement> _screens = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, VisualElement> _dialogs = new Dictionary<string, VisualElement>();
        private IVisualElementScheduledItem _fadeIn;

        public ScreenHost(VisualElement root)
        {
            Root = root;
            root.Query<VisualElement>(className: ScreenClass).ForEach(e => Add(_screens, e));
            root.Query<VisualElement>(className: DialogClass).ForEach(e => Add(_dialogs, e));
            foreach (var element in _screens.Values)
            {
                element.AddToClassList(HiddenClass);
            }

            foreach (var element in _dialogs.Values)
            {
                element.AddToClassList(HiddenClass);
            }
        }

        public event Action<string> Changed;

        public VisualElement Root { get; }

        public string CurrentScreen { get; private set; }

        public string CurrentDialog { get; private set; }

        public void Show(string screen)
        {
            var target = Find(_screens, screen);
            CloseDialog();
            foreach (var element in _screens.Values)
            {
                element.EnableInClassList(HiddenClass, element != target);
            }

            CurrentScreen = screen;
            Changed?.Invoke(screen);
        }

        public void Open(string dialog)
        {
            var target = Find(_dialogs, dialog);
            CloseDialog();
            target.RemoveFromClassList(HiddenClass);

            _fadeIn = target.schedule.Execute(() => target.AddToClassList(OpenClass)).StartingIn(16);
            CurrentDialog = dialog;
            Changed?.Invoke(dialog);
        }

        public void CloseDialog()
        {
            if (CurrentDialog == null)
            {
                return;
            }

            _fadeIn?.Pause();
            _fadeIn = null;
            var element = _dialogs[CurrentDialog];
            element.RemoveFromClassList(OpenClass);
            element.AddToClassList(HiddenClass);
            CurrentDialog = null;
        }

        private static void Add(Dictionary<string, VisualElement> map, VisualElement element)
        {
            if (string.IsNullOrEmpty(element.name))
            {
                throw new InvalidOperationException($"a {string.Join(" ", element.GetClasses())} element needs a name in the UXML");
            }

            map.Add(element.name, element);
        }

        private static VisualElement Find(Dictionary<string, VisualElement> map, string name)
        {
            return map.TryGetValue(name, out var element) ? element : throw new ArgumentException($"no such screen or dialog in the UXML: {name}");
        }
    }
}
