using System;
using LiquidSort.Core;
using LiquidSort.Foundation.Ports;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class LevelsPresenter
    {
        private readonly VisualElement _root;
        private readonly GameModel _model;
        private readonly UiView _ui;
        private readonly ScreenHost _screens;
        private readonly IAudio _audio;
        private readonly MenuPresenter _menu;
        private readonly Camera _camera;
        private readonly IInput _input;
        private readonly int _thinkPerFrame;
        private readonly string _homeScreen;
        private readonly Func<float, float, bool> _uiTakes;
        private readonly Func<VisualElement, Rect> _worldRect;
        private BoardView _board;
        private bool _subscribed;
        private string _pendingDialog;
        private float _pendingDelay;
        private Rect _lastField;

        public LevelsPresenter(VisualElement root, GameModel model, UiView ui, ScreenHost screens, IAudio audio, MenuPresenter menu, Camera camera, IInput input,
            int thinkPerFrame, string homeScreen, Func<float, float, bool> uiTakes, Func<VisualElement, Rect> worldRect)
        {
            _root = root;
            _model = model;
            _ui = ui;
            _screens = screens;
            _audio = audio;
            _menu = menu;
            _camera = camera;
            _input = input;
            _thinkPerFrame = thinkPerFrame;
            _homeScreen = homeScreen;
            _uiTakes = uiTakes;
            _worldRect = worldRect;
        }

        public BoardView Board
        {
            set
            {
                _board = value;
                if (_subscribed)
                {
                    _board.PourFinished += OnPourFinished;
                }
            }
        }

        public void Wire(Wiring wiring)
        {
            wiring.Click(UiNames.Pause, () =>
            {
                if (_model.Phase == GamePhase.Playing)
                {
                    _screens.Open(UiNames.PauseDialog);
                }
            });
            wiring.Click(UiNames.Resume, () => _screens.CloseDialog());
            wiring.Click(UiNames.Restart, () =>
            {
                _screens.CloseDialog();
                _model.Restart();
            });
            wiring.Click(UiNames.PauseHome, () =>
            {
                _screens.CloseDialog();
                _model.Home();
            });
            wiring.Click(UiNames.Undo, () => UseHelper(Helper.Undo));
            wiring.Click(UiNames.Shuffle, () => UseHelper(Helper.Shuffle));
            wiring.Click(UiNames.AddBottle, () => UseHelper(Helper.AddBottle));
            wiring.Click(UiNames.StuckUndo, () => UseHelper(Helper.Undo));
            wiring.Click(UiNames.StuckAdd, () => UseHelper(Helper.AddBottle));
            wiring.Click(UiNames.TryAgain, () => _model.TryAgain());
            wiring.Click(UiNames.StuckHome, () =>
            {
                _screens.CloseDialog();
                _model.Home();
            });
            wiring.Click(UiNames.Next, () =>
            {
                _screens.CloseDialog();
                _model.Next();
            });
            wiring.Click(UiNames.WonHome, () =>
            {
                _screens.CloseDialog();
                _model.Home();
            });
            wiring.Click(UiNames.SpendYes, () =>
            {
                _screens.CloseDialog();
                _model.ConfirmSpend();
                ReopenStuck();
            });
            wiring.Click(UiNames.SpendNo, () =>
            {
                _screens.CloseDialog();
                _model.CancelSpend();
                ReopenStuck();
            });
        }

        public void Tick(bool back, float dt)
        {
            if (_board == null)
            {
                return;
            }

            if (back)
            {
                Back();
            }

            Rect field = FieldRect();
            if (field.width > 0f && (Mathf.Abs(field.width - _lastField.width) > 0.01f || Mathf.Abs(field.height - _lastField.height) > 0.01f || Mathf.Abs(field.y - _lastField.y) > 0.01f) && !_board.Busy)
            {
                _lastField = field;
                _board.Layout(field);
            }

            if (_input.TryGetPress(out float x, out float y))
            {
                Press(x, y);
            }

            if (!_board.Busy)
            {
                _model.Think(_thinkPerFrame);
            }

            _board.Update(dt);
            _ui.Update(dt);
            _ui.UnderDialog(_screens.CurrentDialog != null);
            _board.Hint(_model.Phase == GamePhase.Playing && !_board.Busy && _screens.CurrentDialog == null && _model.Puzzle != null ? _model.Puzzle.HintBottle : -1);
            if (_model.Phase == GamePhase.Stuck && _pendingDialog == null && _screens.CurrentDialog == null && _model.PendingSpend == null && !_board.Busy)
            {
                Pending(UiNames.Stuck, 0.3f);
            }

            if (_pendingDialog != null && !_board.Busy && _screens.CurrentDialog == null)
            {
                _pendingDelay -= dt;
                if (_pendingDelay <= 0f)
                {
                    string dialog = _pendingDialog;
                    _pendingDialog = null;
                    _screens.Open(dialog);
                }
            }
        }

        private void Press(float x, float y)
        {
            if (_screens.CurrentScreen != UiNames.Game || _screens.CurrentDialog != null || _board.Busy || _uiTakes(x, y))
            {
                return;
            }

            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(x, _camera.pixelHeight - y, 10f));
            int bottle = _board.BottleAt(world);
            if (bottle >= 0)
            {
                _model.Tap(bottle);
            }
            else
            {
                _model.TapBackground();
            }
        }

        private Rect FieldRect()
        {
            Rect world = _worldRect(_root.Q(UiNames.Field));
            return world.width > 0f ? Rect.MinMaxRect(world.xMin + 0.1f, world.yMin, world.xMax - 0.1f, world.yMax) : default;
        }

        public void ShowBoard()
        {
            _screens.Show(UiNames.Game);
            _lastField = FieldRect();
            _board.Show(_model.Puzzle.State, _lastField);
            _board.Select(_model.Puzzle.Selected);
            _ui.ShowLevel(_model.Level);
            _ui.ShowWallet(_model);
        }

        public void Subscribe()
        {
            _subscribed = true;
            if (_board != null)
            {
                _board.PourFinished += OnPourFinished;
            }

            _model.PhaseChanged += OnPhase;
            _model.BoardReset += OnBoardReset;
            _model.SelectionChanged += OnSelection;
            _model.PourDone += OnPour;
            _model.TapRefused += OnRefused;
            _model.LevelWon += OnWon;
            _model.StuckFound += OnStuck;
            _model.WalletChanged += OnWallet;
            _model.SpendAsked += OnSpendAsked;
            _model.HelperRefused += OnHelperRefused;
            _model.HelperUsed += OnHelperUsed;
            _model.TipShown += OnTip;
        }

        public void Unsubscribe()
        {
            _subscribed = false;
            if (_board != null)
            {
                _board.PourFinished -= OnPourFinished;
            }

            _model.PhaseChanged -= OnPhase;
            _model.BoardReset -= OnBoardReset;
            _model.SelectionChanged -= OnSelection;
            _model.PourDone -= OnPour;
            _model.TapRefused -= OnRefused;
            _model.LevelWon -= OnWon;
            _model.StuckFound -= OnStuck;
            _model.WalletChanged -= OnWallet;
            _model.SpendAsked -= OnSpendAsked;
            _model.HelperRefused -= OnHelperRefused;
            _model.HelperUsed -= OnHelperUsed;
            _model.TipShown -= OnTip;
        }

        private void OnSelection(SelectionChanged e)
        {
            _board?.Select(e.Bottle);
            if (e.Bottle >= 0)
            {
                _audio.Play(Sounds.Lift);
            }
        }

        private void OnPour(PourDone e)
        {
            _board?.Pour(e.Result, _model.Puzzle.State);
            _audio.Play(Sounds.Pour);
            _ui.ShowWallet(_model);
        }

        private void OnRefused(TapRefused e)
        {
            if (e.Reason == Refusal.SameBottle)
            {
                return;
            }

            _board?.Shake(e.Bottle);
            _ui.Notice(_ui.RefusalText(e.Reason, e.LidColor));
            _audio.Play(Sounds.Nope);
        }

        private void OnWon(LevelWon e)
        {
            _ui.ShowWon(e, _model.Level);
            _ui.ClearMessages();
            Pending(UiNames.Won, 0.9f);
            if (_board == null || !_board.Busy)
            {
                Celebrate();
            }
        }

        private void OnStuck(StuckFound e)
        {
            _ui.ShowStuck(e.Reason);
            _ui.ShowWallet(_model);
            Pending(UiNames.Stuck, 0.35f);
            _audio.Play(Sounds.Stuck);
        }

        private void OnWallet(WalletChanged e)
        {
            if (_board == null || !_board.Busy)
            {
                _ui.ShowWallet(_model);
            }
        }

        private void OnSpendAsked(SpendAsked e)
        {
            _ui.ShowSpend(e);
            _screens.Open(UiNames.Spend);
        }

        private void OnHelperRefused(HelperRefused e)
        {
            _ui.Notice(_ui.HelperRefusalText(e));
            _audio.Play(Sounds.Nope);
            if (_model.Phase == GamePhase.Stuck && _screens.CurrentDialog == null)
            {
                Pending(UiNames.Stuck, 0.6f);
            }
        }

        private void OnHelperUsed(HelperUsed e)
        {
            _audio.Play(Sounds.Helper);
        }

        private void OnTip(TipShown e)
        {
            _ui.Tip(_ui.TipText(e.Tip));
        }

        private void OnPhase(PhaseChanged e)
        {
            switch (e.Phase)
            {
                case GamePhase.Home:
                    _pendingDialog = null;
                    _screens.Show(_homeScreen);
                    _ui.ClearMessages();
                    _ui.ShowHome(_model);
                    _menu.ShowPathOnHome();
                    _board?.Clear();
                    break;
                case GamePhase.Playing:
                    if (_screens.CurrentDialog == UiNames.Stuck)
                    {
                        _screens.CloseDialog();
                    }

                    break;
            }
        }

        private void OnBoardReset(BoardReset e)
        {
            _pendingDialog = null;
            if (_screens.CurrentDialog != null)
            {
                _screens.CloseDialog();
            }

            if (e.Change == BoardChange.Started || e.Change == BoardChange.Restarted)
            {
                _ui.ClearMessages();
            }

            if (_board != null)
            {
                ShowBoard();
            }
        }

        private void OnPourFinished()
        {
            _ui.ShowWallet(_model);
            if (_model.Phase == GamePhase.Won)
            {
                Celebrate();
            }
        }

        private void Celebrate()
        {
            _board?.Celebrate();
            _audio.Play(Sounds.Win);
        }

        private void UseHelper(Helper helper)
        {
            if (_board != null && _board.Busy)
            {
                return;
            }

            if (_screens.CurrentDialog == UiNames.Stuck)
            {
                _screens.CloseDialog();
            }

            _model.UseHelper(helper);
            ReopenStuck();
        }

        private void ReopenStuck()
        {
            if (_model.Phase == GamePhase.Stuck && _screens.CurrentDialog == null && _model.PendingSpend == null)
            {
                Pending(UiNames.Stuck, 0.6f);
            }
        }

        private void Pending(string dialog, float delay)
        {
            _pendingDialog = dialog;
            _pendingDelay = delay;
        }

        private void Back()
        {
            if (_screens.CurrentDialog == UiNames.PauseDialog || _screens.CurrentDialog == UiNames.SettingsDialog)
            {
                _screens.CloseDialog();
            }
            else if (_screens.CurrentDialog == UiNames.PrivacyDialog)
            {
                _menu.ClosePrivacy();
            }
            else if (_screens.CurrentDialog == UiNames.Spend)
            {
                _screens.CloseDialog();
                _model.CancelSpend();
                ReopenStuck();
            }
            else if (_screens.CurrentDialog == null && _model.Phase == GamePhase.Playing)
            {
                _screens.Open(UiNames.PauseDialog);
            }
        }
    }
}
