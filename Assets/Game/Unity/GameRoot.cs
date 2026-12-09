using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class GameRoot : MonoBehaviour
    {
        private const float DesignHalfWidth = 5.4f;
        private const float DesignHalfHeight = 9.6f;

        [SerializeField] private UIDocument _document;
        [SerializeField] private DeviceOverride _capture;
        [SerializeField] private TextAsset _configCsv;
        [SerializeField] private TextAsset _localizationCsv;
        [SerializeField] private TextAsset _levelsCsv;
        [SerializeField] private TextAsset _ordersCsv;
        [SerializeField] private Material _spriteMaterial;
        [SerializeField] private ContentCatalog _content;
        [SerializeField] private AnalyticsSettings _analyticsSettings;

        private ScreenHost _screens;
        private VisualElement _root;
        private Camera _camera;
        private GameModel _model;
        private IInput _input;
        private IAudio _audio;
        private Palette _palette;
        private UiView _ui;
        private ArtSet _art;
        private BoardView _board;
        private PathPresenter _path;
        private PotionCourse _course;
        private AnalyticsService _analytics;
        private Wiring _wiring;
        private MenuPresenter _menu;
        private LevelsPresenter _levels;

        private bool _app;
        private bool _inPath;
        private MotionTimes _times;
        private int _thinkPerFrame;
        private bool _captured;
        private MadeArt _made;
        private VisualElement _tree;
        private bool _viewsHaveArt;
        private float _tipSeconds;
        private float _refusalSeconds;
        private ShopTimes _shopTimes;

        public static string EditorSaveFolder => System.IO.Path.Combine(Application.persistentDataPath, "editor-saves");

        private static string GameSaveFolder(string root) => System.IO.Path.Combine(root, "saves");

        private static string PrivacyFolder(string root) => System.IO.Path.Combine(root, "privacy");

        public GameModel Model => _model;

        public BoardView Board => _board;

        public ScreenHost Screens => _screens;

        public bool Ready => _board != null;

        private void Awake()
        {
            var config = new ConfigTable(_configCsv.text);
            _thinkPerFrame = config.Int(ConfigKeys.StuckPerFrame);
            _tipSeconds = config.Float(ConfigKeys.TipSeconds);
            _refusalSeconds = config.Float(ConfigKeys.RefusalSeconds);
            _shopTimes = new ShopTimes(config.Float(ConfigKeys.ShopDoorSeconds), config.Float(ConfigKeys.ShopCounterSeconds), config.Float(ConfigKeys.ShopHandoverSeconds));
            _times = new MotionTimes
            {
                Lift = config.Float(ConfigKeys.AnimLift),
                Fly = config.Float(ConfigKeys.AnimFly),
                Pour = config.Float(ConfigKeys.AnimPour),
                Return = config.Float(ConfigKeys.AnimReturn),
                ShortScale = config.Float(ConfigKeys.AnimShortScale),
                LiftShare = config.Float(ConfigKeys.LiftHeight),
            };

            _captured = _capture != null && (DeviceOverride.Requested || DeviceOverride.DeviceRequested);

            if (!_captured)
            {
                Application.targetFrameRate = 60;
            }

            GameRules rules = Rules(config);
            bool ownSave = !_captured || AppStart.Profile != null;

            bool potion = AppStart.PathAlone;
            _app = !potion && !AppStart.Levels;
            string saveRoot = Application.isEditor ? AppStart.SaveRoot ?? EditorSaveFolder : Application.persistentDataPath;
            ISaveStorage storage = potion ? new FakeSaveStorage()
                : _captured ? AppStart.CaptureSave?.Invoke(rules) ?? new FakeSaveStorage()
                : !_app && Application.isEditor ? new FileSaveStorage(EditorSaveFolder) : new FileSaveStorage(GameSaveFolder(saveRoot));
            _model = new GameModel(rules, new LevelBook(_levelsCsv.text), storage, new LevelBook(_ordersCsv.text, GameMode.Orders));
            if (!string.IsNullOrEmpty(_model.SaveProblem))
            {
                Debug.LogWarning("GameRoot: " + _model.SaveProblem);
            }

            _camera = Camera.main;
            _input = _capture != null && DeviceOverride.Requested ? _capture.Bot : (IInput)new PointerInput();
            _audio = new UnityAudio(gameObject, _content) { Muted = !_model.Preferences.Sound };
            _made = new MadeArt();
            if (potion || _app)
            {
                ISaveStorage lessonSave = ownSave ? new FileSaveStorage(PathPresenter.SaveFolder(saveRoot)) : (ISaveStorage)new FakeSaveStorage();
                _course = new PotionCourse(AppStart.LessonSave?.Invoke(lessonSave) ?? lessonSave, true);
            }

            if (_app)
            {
                var privacy = new PrivacyService(_captured ? new FakeSaveStorage() : (ISaveStorage)new FileSaveStorage(PrivacyFolder(saveRoot)));
                var build = new TelemetryBuild(Application.version, BuildId(), PlatformName(), Debug.isDebugBuild ? "dev" : "test");
                _analytics = new AnalyticsService(AnalyticsBackends.Native?.Invoke(), privacy, AnalyticsBackends.Key ?? TestKey(), build);
                _course.Report(new PlayTelemetry(_analytics, privacy, build));
            }

            if (potion)
            {
                Preferences preferences = _model.Preferences;
                bool sound = _course.First.Sound;
                bool shortMotion = preferences.ShortMotion || AppStart.ShortMotion;
                if (preferences.Sound != sound || preferences.ShortMotion != shortMotion)
                {
                    _model.SetPreferences(sound, preferences.Symbols, shortMotion, preferences.Language);
                    _audio.Muted = !sound;
                }
            }

            AppStart.Service?.Invoke(gameObject);
        }

        private void OnEnable()
        {
            bool first = _tree == null;
            if (_document.rootVisualElement != _tree)
            {
                _tree = _document.rootVisualElement;
                MakeViews();
            }

            _palette.Changed += OnPalette;
            _menu.Wire(_wiring);
            _levels.Wire(_wiring);
            _levels.Subscribe();
            _path?.Wire(_wiring, _menu);

            if (first)
            {
                _menu.ShowStart();
            }
        }

        private void OnDisable()
        {
            _wiring?.Unwire();
            _levels?.Unsubscribe();
            if (_palette != null)
            {
                _palette.Changed -= OnPalette;
            }
        }

        private void OnDestroy()
        {
            _analytics?.Dispose();
            _path?.Dispose();
            _board?.Dispose();
            _made?.DestroyAll();
        }

        private void MakeViews()
        {
            _root = _tree.Q(UiNames.Root);
            _screens = new ScreenHost(_root);
            ScreenProfile profile = _capture != null && DeviceOverride.Requested ? _capture.Profile : null;
            SafeAreas.Keep(_root, _root.Q(UiNames.Safe), profile != null ? (ISafeArea)profile : new ScreenSafeArea());
            _ui = new UiView(_root, MakeText(), _tipSeconds, _refusalSeconds);
            _palette = new Palette(_root);
            _viewsHaveArt = false;
            if (_course != null)
            {
                _path?.Dispose();
                _path = new PathPresenter(_root, _course, _model, _ui, _audio, PanelToWorld, _camera, _spriteMaterial, _made, _content, _shopTimes) { InApp = _app };
            }

            _wiring = new Wiring(_root, _audio);
            _menu = new MenuPresenter(_root, _model, _ui, _screens, _audio, _path, _app, HomeScreen, Play, MakeText, _analytics);
            _levels = new LevelsPresenter(_root, _model, _ui, _screens, _audio, _menu, _camera, _input, _thinkPerFrame, HomeScreen, UiTakes, WorldRect);
        }

        private string TestKey()
        {
            return _analyticsSettings != null ? _analyticsSettings.TestKey : null;
        }

        private static string BuildId()
        {
            var probe = new VisualElement();
            return probe.childCount > 0 && probe[0] is Label id ? id.text : "";
        }

        private static string PlatformName()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.Android:
                    return "android";
                case RuntimePlatform.IPhonePlayer:
                    return "ios";
                case RuntimePlatform.WebGLPlayer:
                    return "webgl";
                case RuntimePlatform.WindowsPlayer:
                    return "windows";
                default:
                    return Application.isEditor ? "editor" : Application.platform.ToString().ToLowerInvariant();
            }
        }

        private string HomeScreen => _path != null && !_app ? UiNames.Potion : UiNames.Home;

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _model?.Save();
                _path?.Suspend();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                _path?.LoseFocus();
            }
        }

        private void Update()
        {
            bool back = BackKey.WasPressedThisFrame();
            if (_camera != null)
            {
                WorldView.Fit(_camera, DesignHalfWidth, DesignHalfHeight);
            }

            if (_path != null && (!_app || _inPath))
            {
                if (back)
                {
                    _path.Back();
                }

                if (_board != null && _input.TryGetPress(out float px, out float py) && !UiTakes(px, py))
                {
                    _path.Press(_camera.ScreenToWorldPoint(new Vector3(px, _camera.pixelHeight - py, 10f)));
                }

                if (_app && _path.AtMenu)
                {
                    LeavePath();
                    return;
                }

                float step = Time.deltaTime;
                _board?.Update(step);
                _path.Tick(step);
                return;
            }

            _levels.Tick(back, Time.deltaTime);
        }

        private void OnPalette()
        {
            if (_viewsHaveArt)
            {
                return;
            }

            _viewsHaveArt = true;
            if (_board != null)
            {
                _ui.ApplyArt(_art);
                _menu.Board = _board;
                _levels.Board = _board;
                _path?.Bind(_palette, _board);
                return;
            }

            _art = new ArtSet(_palette, _made, _content);
            _ui.ApplyArt(_art);
            _camera.backgroundColor = _palette.FieldDeep;
            _board = new BoardView(_camera, _art, _palette, _spriteMaterial, _times, _made)
            {
                ShortMotion = _model.Preferences.ShortMotion,
                Symbols = _model.Preferences.Symbols,
            };
            _menu.Board = _board;
            _levels.Board = _board;

            _board.UseBackdrop(_content.Sprite(ArtKeys.WorkbenchRender));
            _board.Corked += () => _audio.Play(Sounds.Cork);
            _board.Mixed += () => _audio.Play(Sounds.Mix);
            _path?.Bind(_palette, _board);
            if (_model.Puzzle != null && _model.Phase != GamePhase.Home)
            {
                _levels.ShowBoard();
            }
        }

        private bool UiTakes(float x, float y)
        {
            IPanel panel = _root.panel;
            if (panel == null)
            {
                return false;
            }

            Vector2 point = new Vector2(x, y) / PixelsPerPoint;
            for (VisualElement e = panel.Pick(point); e != null; e = e.hierarchy.parent)
            {
                if (e is Button || e.ClassListContains(ScreenHost.DialogClass) || e.ClassListContains(Coach.ShadeClass))
                {
                    return true;
                }
            }

            return false;
        }

        private float PixelsPerPoint => _camera.pixelWidth / Mathf.Max(1f, _document.rootVisualElement.worldBound.width);

        private Rect WorldRect(VisualElement element)
        {
            Rect bound = element.worldBound;
            return float.IsNaN(bound.width) || bound.width <= 1f || bound.height <= 1f ? default : PanelToWorld(bound);
        }

        private Rect PanelToWorld(Rect bound)
        {
            float ppp = PixelsPerPoint;
            Vector3 min = _camera.ScreenToWorldPoint(new Vector3(bound.xMin * ppp, _camera.pixelHeight - bound.yMax * ppp, 10f));
            Vector3 max = _camera.ScreenToWorldPoint(new Vector3(bound.xMax * ppp, _camera.pixelHeight - bound.yMin * ppp, 10f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Play()
        {
            if (_app)
            {
                EnterPath();
                return;
            }

            _model.Play();
        }

        private void EnterPath()
        {
            _inPath = true;
            _screens.Show(UiNames.Potion);
            _path.Enter();
        }

        private void LeavePath()
        {
            _inPath = false;
            _path.Leave();
            _screens.Show(UiNames.Home);
            _ui.ShowHome(_model);
            _ui.ShowWallet(_model);
            _menu.ShowPathOnHome();
        }

        private Localization MakeText()
        {
            string asked = AppStart.Language ?? (AppStart.PathAlone ? Languages.Russian : null);
            string language = Languages.Pick(_model.Preferences.Language, asked, Application.systemLanguage == SystemLanguage.Russian);
            return new Localization(_localizationCsv.text, language);
        }

        private static GameRules Rules(ConfigTable config)
        {
            return new GameRules
            {
                StartUndo = config.Int(ConfigKeys.StartUndo),
                StartShuffle = config.Int(ConfigKeys.StartShuffle),
                StartAddBottle = config.Int(ConfigKeys.StartAddBottle),
                PriceUndo = config.Int(ConfigKeys.PriceUndo),
                PriceShuffle = config.Int(ConfigKeys.PriceShuffle),
                PriceAddBottle = config.Int(ConfigKeys.PriceAddBottle),
                RewardNormal = config.Int(ConfigKeys.RewardNormal),
                RewardHard = config.Int(ConfigKeys.RewardHard),
                RewardVeryHard = config.Int(ConfigKeys.RewardVeryHard),
                StuckBudget = config.Int(ConfigKeys.StuckBudget),
                ShuffleBudget = config.Int(ConfigKeys.ShuffleBudget),
                ShuffleTries = config.Int(ConfigKeys.ShuffleTries),
                EndlessColors = config.Int(ConfigKeys.EndlessColors),
                EndlessHiddenMin = config.Int(ConfigKeys.EndlessHiddenMin),
                EndlessHiddenMax = config.Int(ConfigKeys.EndlessHiddenMax),
                EndlessLidsMax = config.Int(ConfigKeys.EndlessLidsMax),
                EndlessBudget = config.Int(ConfigKeys.EndlessBudget),
                EndlessSeed = (ulong)config.Int(ConfigKeys.EndlessSeed),
            };
        }
    }
}
