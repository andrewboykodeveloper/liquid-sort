using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Ads
{
    public sealed class AdDemoPanel : MonoBehaviour
    {
        public const string TestOrder = "demo-order";

        public const string Environment = "test";

        private RewardedFlow _flow;
        private AdConsent _consent;
        private ConfigClient _config;
        private RewardLedger _ledger;
        private FixtureTransport _fixture;
        private Texts _texts;
        private VisualElement _dialog;
        private Label _consentNote;
        private Label _configNote;
        private Label _status;
        private Label _credits;
        private Button _allow;
        private Button _deny;
        private Button _configButton;
        private Button _show;
        private bool _soundWasPaused;
        private float _nextNote;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Open()
        {
            Func<IRewardedAds> backend = AdsBackends.Rewarded;
            if (backend == null)
            {
                return;
            }

            var host = new GameObject("Ad demo");
            DontDestroyOnLoad(host);
            host.AddComponent<AdDemoPanel>().Begin(backend());
        }

        private void Begin(IRewardedAds ads)
        {
            var store = new FileAdDemoStore(Path.Combine(Application.persistentDataPath, "addemo"));
            Func<DateTime> clock = () => DateTime.UtcNow;
            _texts = new Texts(Application.systemLanguage == SystemLanguage.Russian);
            _consent = new AdConsent(store);
            _ledger = new RewardLedger(store);
            _fixture = new FixtureTransport();
            _config = new ConfigClient(_fixture, store, new ConfigExpectation(Application.identifier, Environment, BuildNumber()), clock,
                () => UnityEngine.Random.value);
            _flow = new RewardedFlow(ads, _consent, _config, _ledger, clock);
            _flow.Changed += Refresh;
            _flow.Screen += OnScreen;
            _config.Applied += c => Debug.Log("AdDemo: config revision " + c.Revision + " applied, new rewarded shows " + (c.RewardedAdsEnabled ? "on" : "off"));
            _consent.Changed += (previous, now) =>
            {
                Debug.Log("AdDemo: ad choice " + previous + " -> " + now);
                Refresh();
            };
            Debug.Log("AdDemo: " + ads.Name + "; ad choice " + _consent.Choice + "; test credits " + _ledger.Credits);
            _config.Fetch();
            Build();
            Refresh();
        }

        private void Update()
        {
            _flow?.Tick();
            if (_dialog != null && Time.unscaledTime >= _nextNote)
            {
                _nextNote = Time.unscaledTime + 1f;
                Refresh();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                _config?.Fetch();
            }
        }

        private void ServeConfig(bool rewarded)
        {
            int revision = (_config.Active?.Revision ?? 0) + 1;
            string body = "{\"schema_version\":1,\"environment\":\"" + Environment + "\",\"app_id\":\"" + Application.identifier +
                "\",\"platform\":\"android\",\"revision\":" + revision.ToString(CultureInfo.InvariantCulture) +
                ",\"min_build_number\":1,\"max_build_number\":2147483647,\"features\":{\"rewarded_ads_enabled\":" + (rewarded ? "true" : "false") +
                "},\"experiments\":[]}";
            _fixture.Served = FetchResult.Ok(body, "\"r" + revision.ToString(CultureInfo.InvariantCulture) + "\"");
            if (!_config.Fetch(test: true))
            {
                Debug.Log("AdDemo: the test config waits for the request under way");
            }

            Refresh();
        }

        private void OnScreen(bool taken)
        {
            if (taken)
            {
                _soundWasPaused = AudioListener.pause;
                AudioListener.pause = true;
            }
            else
            {
                AudioListener.pause = _soundWasPaused;
            }
        }

        private void Build()
        {
            UIDocument document = FindAnyObjectByType<UIDocument>();
            if (document == null)
            {
                Debug.LogWarning("AdDemo: no UI to show the panel on");
                return;
            }

            _dialog = new VisualElement { name = "addemo-dialog" };
            _dialog.AddToClassList("dialog");
            _dialog.AddToClassList("open");
            var card = new VisualElement { name = "addemo-card" };
            card.AddToClassList("dialog-card");
            _dialog.Add(card);
            card.Add(Text("addemo-title", "dialog-title", _texts.Title));
            card.Add(Text("addemo-about", "dialog-text", _texts.About));
            _consentNote = card.AddLabel("addemo-consent", "dialog-note");
            _allow = card.AddButton("addemo-allow", _texts.Allow, false, () => _consent.Set(AdChoice.Allowed));
            _deny = card.AddButton("addemo-deny", _texts.Refuse, false, () => _consent.Set(AdChoice.Denied));
            _configNote = card.AddLabel("addemo-config", "dialog-note");
            _configButton = card.AddButton("addemo-config-switch", _texts.ConfigOn, false, () => ServeConfig(!_config.RewardedAllowed));
            _show = card.AddButton("addemo-show", _texts.Show, false, () => _flow.Start(TestOrder));
            _status = card.AddLabel("addemo-status", "dialog-text");
            _credits = card.AddLabel("addemo-credits", "dialog-note");
            card.AddButton("addemo-close", _texts.Close, true, Close);
            document.rootVisualElement.Add(_dialog);
        }

        private void Refresh()
        {
            if (_dialog == null)
            {
                return;
            }

            AdChoice choice = _consent.Choice;
            _consentNote.text = choice == AdChoice.Allowed ? _texts.ConsentAllowed : choice == AdChoice.Denied ? _texts.ConsentDenied : _texts.ConsentNone;
            _allow.style.display = choice == AdChoice.Allowed ? DisplayStyle.None : DisplayStyle.Flex;
            _deny.style.display = choice == AdChoice.Denied ? DisplayStyle.None : DisplayStyle.Flex;
            _deny.text = choice == AdChoice.Allowed ? _texts.Revoke : _texts.Refuse;
            AdsConfig active = _config.Active;
            _configNote.text = active == null ? _texts.ConfigBuiltIn
                : !_config.Fresh ? _texts.ConfigStale
                : string.Format(CultureInfo.InvariantCulture, active.RewardedAdsEnabled ? _texts.ConfigOnRevision : _texts.ConfigOffRevision, active.Revision);
            _configButton.text = _config.RewardedAllowed ? _texts.ConfigOff : _texts.ConfigOn;
            _show.SetEnabled(!_flow.Busy);
            _status.text = _texts.Status(_flow.Status);
            _credits.text = string.Format(CultureInfo.InvariantCulture, _texts.Credits, _ledger.CreditsFor(TestOrder));
        }

        private void Close()
        {
            Debug.Log("AdDemo: the test is closed");
            _dialog?.RemoveFromHierarchy();
            _dialog = null;
        }

        private static Label Text(string name, string style, string text)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(style);
            return label;
        }

        private static int BuildNumber()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject manager = activity.Call<AndroidJavaObject>("getPackageManager"))
                using (AndroidJavaObject info = manager.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0))
                {
                    return info.Get<int>("versionCode");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("AdDemo: the build number could not be read (" + e.GetType().Name + ")");
                return 0;
            }
#else
            return 1;
#endif
        }

        private sealed class Texts
        {
            private readonly bool _ru;

            public Texts(bool russian)
            {
                _ru = russian;
            }

            public string Title => _ru ? "Демо рекламы" : "Ad demo";

            public string About => _ru
                ? "Служебный экран тестовой сборки. Объявление тестовое, его кредиты не входят в игру."
                : "A service screen of the test build. The ad is a test one, and its credits are not part of the game.";

            public string ConsentNone => _ru ? "Реклама: выбор не сделан" : "Ads: no choice yet";

            public string ConsentAllowed => _ru ? "Реклама: разрешена" : "Ads: allowed";

            public string ConsentDenied => _ru ? "Реклама: не разрешена" : "Ads: not allowed";

            public string Allow => _ru ? "Разрешить рекламу" : "Allow ads";

            public string Refuse => _ru ? "Отказаться от рекламы" : "Refuse ads";

            public string Revoke => _ru ? "Отозвать согласие" : "Revoke consent";

            public string ConfigBuiltIn => _ru ? "Показы: выключены, значение сборки" : "Shows: off, the build's own value";

            public string ConfigStale => _ru ? "Показы: выключены, конфиг устарел" : "Shows: off, the config is out of date";

            public string ConfigOnRevision => _ru ? "Показы: включены, ревизия {0}" : "Shows: on, revision {0}";

            public string ConfigOffRevision => _ru ? "Показы: выключены, ревизия {0}" : "Shows: off, revision {0}";

            public string ConfigOn => _ru ? "Тестовый конфиг: включить показы" : "Test config: shows on";

            public string ConfigOff => _ru ? "Тестовый конфиг: выключить показы" : "Test config: shows off";

            public string Show => _ru ? "Показать рекламу" : "Show the ad";

            public string Credits => _ru ? "Тестовые кредиты: {0}" : "Test credits: {0}";

            public string Close => _ru ? "Закрыть тест" : "Close the test";

            public string Status(AdStatus status)
            {
                switch (status)
                {
                    case AdStatus.NoConsent:
                        return _ru ? "Нет согласия на рекламу" : "No consent to ads";
                    case AdStatus.SwitchedOff:
                        return _ru ? "Показы выключены конфигом" : "Shows are off in the config";
                    case AdStatus.Loading:
                        return _ru ? "Загрузка" : "Loading";
                    case AdStatus.Showing:
                        return _ru ? "Показ" : "Showing";
                    case AdStatus.Closing:
                        return _ru ? "Закрыто, ждём награду" : "Closed, waiting for the reward";
                    case AdStatus.Rewarded:
                        return _ru ? "Награда выдана" : "Reward given";
                    case AdStatus.NoReward:
                        return _ru ? "Закрыто без награды" : "Closed without a reward";
                    case AdStatus.Unavailable:
                        return _ru ? "Реклама недоступна" : "Ad unavailable";
                    case AdStatus.NotWritten:
                        return _ru ? "Награда не записана" : "The reward could not be saved";
                    default:
                        return "";
                }
            }
        }
    }

    internal static class PanelParts
    {
        public static Label AddLabel(this VisualElement card, string name, string style)
        {
            var label = new Label { name = name };
            label.AddToClassList(style);
            card.Add(label);
            return label;
        }

        public static Button AddButton(this VisualElement card, string name, string text, bool primary, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("btn");
            if (primary)
            {
                button.AddToClassList("btn-primary");
            }

            card.Add(button);
            return button;
        }
    }
}
