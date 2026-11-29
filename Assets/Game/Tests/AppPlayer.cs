using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace LiquidSort.Tests
{
    internal sealed class AppPlayer : IDisposable
    {
        public const float Patience = 15f;

        private readonly InputSettings.BackgroundBehavior _background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private readonly Mouse _mouse;
        private readonly Keyboard _keyboard;
        private readonly List<string> _spotlights = new List<string>();
        private Localization _text;
        private bool _spotUp;

        public AppPlayer(string saves)
        {
            Saves = Path.Combine(saves, TestContext.CurrentContext.Test.Name);
            if (Directory.Exists(Saves))
            {
                Directory.Delete(Saves, true);
            }

            AppStart.SaveRoot = Saves;
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _mouse = InputSystem.AddDevice<Mouse>();
            _mouse.MakeCurrent();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public string Saves { get; }

        public string GameFolder => Path.Combine(Saves, "saves");

        public string PathFolder => Path.Combine(Saves, "review-nav", "first-potion-01");

        public GameRoot Root { get; private set; }

        public VisualElement Ui { get; private set; }

        public string Language => _text.Language;

        public IReadOnlyList<string> Spotlights => _spotlights;

        public void Dispose()
        {
            if (Root != null)
            {
                Object.Destroy(Root.gameObject);
            }

            Time.timeScale = 1f;
            AppStart.SaveRoot = null;
            InputSystem.RemoveDevice(_mouse);
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            if (Directory.Exists(Saves))
            {
                Directory.Delete(Saves, true);
            }
        }

        public void Keep(string folder, string key, string fixture)
        {
            Write(folder, key, File.ReadAllText(Path.Combine(Application.dataPath, "Game", "Tests", "Saves", fixture + ".txt")));
        }

        public void Write(string folder, string key, string text)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, key + ".txt"), text.Replace("\r\n", "\n"));
        }

        public IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/Bootstrap.unity");
            Root = null;
            for (int i = 0; i < 300 && (Root == null || !Root.Ready); i++)
            {
                Root = Object.FindAnyObjectByType<GameRoot>();
                yield return null;
            }

            Assert.That(Root, Is.Not.Null, "no GameRoot in the scene");
            Assert.That(Root.Ready, Is.True, "the theme's colors never arrived");
            Ui = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return Until(() => Shown(UiNames.Play), "the main menu");

            string csv = File.ReadAllText(Path.Combine(Application.dataPath, "Game", "Data", "Localization.csv"));
            var russian = new Localization(csv, Languages.Russian);
            _text = Ui.Q<Button>(UiNames.Play).text == russian.Get(TextKeys.Play) ? russian : new Localization(csv, Languages.English);
            Assert.That(Ui.Q<Button>(UiNames.Play).text, Is.EqualTo(_text.Get(TextKeys.Play)), "the main button speaks neither language");
        }

        public string Text(string key)
        {
            return _text.Get(key);
        }

        public string Format(string key, params object[] args)
        {
            return _text.Format(key, args);
        }

        public string Words(string name)
        {
            Label label = Ui.Q<Label>(name);
            Assert.That(label, Is.Not.Null, "no label " + name);
            string text = label.text;
            int tag = text.IndexOf('>');
            return text.StartsWith("<line-height", StringComparison.Ordinal) && tag >= 0 ? text.Substring(tag + 1) : text;
        }

        public bool Shown(string name)
        {
            VisualElement element = Ui.Q(name);
            return element != null && Shown(element);
        }

        public static bool Shown(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
            {
                IResolvedStyle style = e.resolvedStyle;
                if (e.ClassListContains(ScreenHost.HiddenClass) || style.display == DisplayStyle.None || style.visibility == Visibility.Hidden || style.opacity < 0.5f)
                {
                    return false;
                }
            }

            return true;
        }

        public bool Takes(string name)
        {
            Button button = Ui.Q<Button>(name);
            return button != null && Shown(button) && button.pickingMode == PickingMode.Position && button.enabledInHierarchy && OnTop(button, button.worldBound.center);
        }

        public bool OnTop(VisualElement element, Vector2 at)
        {
            for (VisualElement e = Ui.panel.Pick(at); e != null; e = e.hierarchy.parent)
            {
                if (e == element)
                {
                    return true;
                }
            }

            return false;
        }

        public IEnumerator Press(string button)
        {
            yield return Until(() => Takes(button), "the button " + button);
            Button element = Ui.Q<Button>(button);
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = element;
                element.SendEvent(e);
            }

            yield return null;
        }

        public IEnumerator PressUntil(string button, Func<bool> took, string what)
        {
            for (int i = 0; i < 10 && !took(); i++)
            {
                yield return Press(button);
                float end = Time.realtimeSinceStartup + 1f;
                while (!took() && Time.realtimeSinceStartup < end)
                {
                    yield return null;
                }
            }

            Assert.That(took(), Is.True, "never took: " + what);
        }

        public void Sweep(VisualElement touch, VisualElement board, Rect area, float row)
        {
            var at = new Vector2(area.xMin, area.yMin);
            Down(touch, board.LocalToWorld(at));
            for (float y = area.yMin; y <= area.yMax; y += row)
            {
                at = new Vector2(at.x, y);
                Move(touch, board.LocalToWorld(at));
                at = new Vector2(at.x < area.center.x ? area.xMax : area.xMin, y);
                Move(touch, board.LocalToWorld(at));
            }

            Up(touch, board.LocalToWorld(at));
        }

        public void TapOn(VisualElement touch, VisualElement board, Vector2 at)
        {
            Down(touch, board.LocalToWorld(at));
            Up(touch, board.LocalToWorld(at));
        }

        public IEnumerator Back()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        public IEnumerator Board(string board, float seconds = Patience)
        {
            yield return Until(() => Shown(board) && Ui.Q(board).Query<Button>().Where(b => Shown(b) && b.pickingMode == PickingMode.Position).First() != null, "the board " + board, seconds);
        }

        public IEnumerator Field(int vessels)
        {
            yield return Until(() => Root.Board.Count == vessels && !Root.Board.Busy, vessels + " vessels on the field");
        }

        public IEnumerator Pour(int from, int to)
        {
            yield return Tap(from);
            yield return Tap(to);
            yield return Until(() => Root.Board.Busy, "a pour from " + from + " into " + to);
            yield return Until(() => !Root.Board.Busy, "the pour from " + from + " into " + to + " drawn");
        }

        public IEnumerator Tap(int vessel)
        {
            Vector2 screen = Vector2.zero;
            float covered = -1f;
            float notBefore = 0f;
            string over = string.Empty;
            yield return Until(() =>
            {
                screen = Camera.main.WorldToScreenPoint(Root.Board.Center(vessel));
                if (Root.Board.Busy || Time.realtimeSinceStartup < notBefore)
                {
                    over = Root.Board.Busy ? "a pour being drawn" : "the moment after a spotlight";
                    return false;
                }

                over = Over(screen);
                if (over == null)
                {
                    return true;
                }

                covered = covered < 0f ? Time.realtimeSinceStartup : covered;
                if (Time.realtimeSinceStartup - covered > 2f && PutAwaySpotlight())
                {
                    covered = -1f;
                    notBefore = Time.realtimeSinceStartup + 0.6f;
                }

                return false;
            }, () => "vessel " + vessel + " in sight, under " + over);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screen }.WithButton(MouseButton.Left, true));
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screen });
            yield return null;
        }

        private string Over(Vector2 screen)
        {
            IPanel panel = Ui.panel;
            Camera camera = Camera.main;
            Vector2 point = new Vector2(screen.x, camera.pixelHeight - screen.y) / (camera.pixelWidth / Mathf.Max(1f, Ui.worldBound.width));
            for (VisualElement e = panel.Pick(point); e != null; e = e.hierarchy.parent)
            {
                if (e is Button || e.ClassListContains(ScreenHost.DialogClass) || e.ClassListContains(Coach.ShadeClass))
                {
                    return (string.IsNullOrEmpty(e.name) ? e.GetType().Name : e.name) + " ." + string.Join(" .", e.GetClasses());
                }
            }

            return null;
        }

        public string Covering()
        {
            for (int vessel = 0; vessel < Root.Board.Count; vessel++)
            {
                string over = Over(Camera.main.WorldToScreenPoint(Root.Board.Center(vessel)));
                if (over != null)
                {
                    return "vessel " + vessel + " under " + over;
                }
            }

            return null;
        }

        public IEnumerator SendAway()
        {
            Broadcast("OnApplicationFocus", false);
            Broadcast("OnApplicationPause", true);
            yield return null;
            Broadcast("OnApplicationPause", false);
            Broadcast("OnApplicationFocus", true);
            yield return null;
        }

        private void Broadcast(string message, bool value)
        {
            foreach (GameObject root in Root.gameObject.scene.GetRootGameObjects())
            {
                root.BroadcastMessage(message, value, SendMessageOptions.DontRequireReceiver);
            }
        }

        public void Down(VisualElement element, Vector2 at)
        {
            Send<PointerDownEvent>(element, EventType.MouseDown, at);
        }

        public void Move(VisualElement element, Vector2 at)
        {
            Send<PointerMoveEvent>(element, EventType.MouseDrag, at);
        }

        public void Up(VisualElement element, Vector2 at)
        {
            Send<PointerUpEvent>(element, EventType.MouseUp, at);
        }

        public bool Spotlit
        {
            get
            {
                VisualElement shade = Ui.Q(className: Coach.ShadeClass);
                if (shade == null)
                {
                    return false;
                }

                for (VisualElement e = shade; e != null; e = e.hierarchy.parent)
                {
                    if (e.ClassListContains(ScreenHost.HiddenClass) || e.resolvedStyle.display == DisplayStyle.None)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public bool SpotlightSays(string key)
        {
            return Spotlit && Ui.Q<Label>(UiNames.PotionCoachWords).text == Text(key);
        }

        public IEnumerator Spotlight(string key)
        {
            yield return Until(() => SpotlightSays(key), "the spotlight " + key);
        }

        public bool PutAwaySpotlight()
        {
            if (!Spotlit)
            {
                return false;
            }

            VisualElement shade = Ui.Q(className: Coach.ShadeClass);
            Down(shade, shade.worldBound.position + new Vector2(8f, shade.worldBound.height * 0.5f));
            return true;
        }

        public IEnumerator Until(Func<bool> shown, string what, float seconds = Patience)
        {
            return Until(shown, () => what, seconds);
        }

        public IEnumerator Until(Func<bool> shown, Func<string> what, float seconds = Patience)
        {
            float end = Time.realtimeSinceStartup + seconds;
            Watch();
            while (!shown() && Time.realtimeSinceStartup < end)
            {
                yield return null;
                Watch();
            }

            Assert.That(shown(), Is.True, "never shown: " + what());
        }

        private void Watch()
        {
            bool up = Ui != null && Spotlit;
            string words = up ? Ui.Q<Label>(UiNames.PotionCoachWords).text : null;
            if (up && (!_spotUp || _spotlights.Count == 0 || _spotlights[_spotlights.Count - 1] != words))
            {
                _spotlights.Add(words);
            }

            _spotUp = up;
        }

        private static void Send<T>(VisualElement element, EventType type, Vector2 at)
            where T : PointerEventBase<T>, new()
        {
            var system = new Event { type = type, mousePosition = at, button = 0, clickCount = 1, pointerType = UnityEngine.PointerType.Mouse };
            using (T e = PointerEventBase<T>.GetPooled(system))
            {
                e.target = element;
                element.SendEvent(e);
            }
        }
    }
}
