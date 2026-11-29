using System;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;
using LiquidSort.Foundation.Unity;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class MenuPresenter
    {
        private readonly VisualElement _root;
        private readonly GameModel _model;
        private readonly UiView _ui;
        private readonly ScreenHost _screens;
        private readonly IAudio _audio;
        private readonly PathPresenter _path;
        private readonly bool _app;
        private readonly string _homeScreen;
        private readonly Action _play;
        private readonly Func<Localization> _text;
        private bool _settingsFromPause;
        private BoardView _board;

        public MenuPresenter(VisualElement root, GameModel model, UiView ui, ScreenHost screens, IAudio audio, PathPresenter path, bool app,
            string homeScreen, Action play, Func<Localization> text)
        {
            _root = root;
            _model = model;
            _ui = ui;
            _screens = screens;
            _audio = audio;
            _path = path;
            _app = app;
            _homeScreen = homeScreen;
            _play = play;
            _text = text;
        }

        public BoardView Board
        {
            set => _board = value;
        }

        public void Wire(Wiring wiring)
        {
            wiring.Click(UiNames.Play, _play);
            wiring.Click(UiNames.Orders, () => _model.Play(GameMode.Orders));
            wiring.Click(UiNames.HomeSettings, () => OpenSettings(false));
            wiring.Click(UiNames.OpenSettings, () => OpenSettings(true));
            wiring.Click(UiNames.Sound, () => SetPreferences(!_model.Preferences.Sound, _model.Preferences.Symbols, _model.Preferences.ShortMotion, _model.Preferences.Language));
            wiring.Click(UiNames.Symbols, () => SetPreferences(_model.Preferences.Sound, !_model.Preferences.Symbols, _model.Preferences.ShortMotion, _model.Preferences.Language));
            wiring.Click(UiNames.Motion, () => SetPreferences(_model.Preferences.Sound, _model.Preferences.Symbols, !_model.Preferences.ShortMotion, _model.Preferences.Language));
            wiring.Click(UiNames.Language, () => SetPreferences(_model.Preferences.Sound, _model.Preferences.Symbols, _model.Preferences.ShortMotion, Languages.Other(_ui.Text.Language)));
            wiring.Click(UiNames.SettingsBack, () =>
            {
                if (_settingsFromPause && _model.Phase == GamePhase.Playing)
                {
                    _screens.Open(UiNames.PauseDialog);
                }
                else
                {
                    _screens.CloseDialog();
                }
            });
        }

        public void ShowStart()
        {
            _ui.ShowHome(_model);
            _ui.ShowWallet(_model);
            _ui.ShowPreferences(_model.Preferences);
            _screens.Show(_homeScreen);
            ShowPathOnHome();
        }

        public void ShowPathOnHome()
        {
            if (_app)
            {
                _root.Q(UiNames.Orders).AddToClassList(ScreenHost.HiddenClass);
            }

            if (_app)
            {
                _root.Q<Label>(UiNames.HomeLevel).text = _path.PathStep();
            }
        }

        public void OpenSettings(bool fromPause)
        {
            _settingsFromPause = fromPause;
            _ui.ShowPreferences(_model.Preferences);
            _screens.Open(UiNames.SettingsDialog);
        }

        public void SetPreferences(bool sound, bool symbols, bool shortMotion, string language)
        {
            bool languageChanged = language != _model.Preferences.Language;
            _model.SetPreferences(sound, symbols, shortMotion, language);
            _audio.Muted = !sound;
            if (languageChanged)
            {
                _ui.ApplyTexts(_text());
                _ui.ShowHome(_model);
                ShowPathOnHome();
                if (_model.Level != null)
                {
                    _ui.ShowLevel(_model.Level);
                }
            }

            _ui.ShowPreferences(_model.Preferences);
            _ui.ShowWallet(_model);
            if (_board != null)
            {
                _board.ShortMotion = shortMotion;
                if (_board.Symbols != symbols)
                {
                    _board.Symbols = symbols;
                    if (_model.Puzzle != null && _model.Phase != GamePhase.Home)
                    {
                        _board.Sync(_model.Puzzle.State, false);
                    }
                }
            }
        }
    }
}
