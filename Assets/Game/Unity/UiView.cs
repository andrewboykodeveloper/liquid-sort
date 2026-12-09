using LiquidSort.Foundation.Unity;
using System.Collections.Generic;
using LiquidSort.Core;
using LiquidSort.Foundation;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class UiView
    {
        private const string UnderDialogClass = "under-dialog";
        private readonly VisualElement _root;
        private bool _underDialog;
        private ArtSet _art;
        private readonly Label _notice;
        private readonly VisualElement _tip;
        private readonly Label _tipText;
        private readonly float _tipSeconds;
        private readonly float _noticeSeconds;
        private Localization _text;
        private float _noticeLeft;
        private float _tipLeft;

        public UiView(VisualElement root, Localization text, float tipSeconds, float noticeSeconds)
        {
            _root = root;
            _text = text;
            _tipSeconds = tipSeconds;
            _noticeSeconds = noticeSeconds;
            _notice = root.Q<Label>(UiNames.Notice);
            _tip = root.Q(UiNames.Tip);
            _tipText = root.Q<Label>(UiNames.TipText);
            _notice.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            _tip.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            ApplyTexts(text);
        }

        public Localization Text => _text;

        public void ApplyTexts(Localization text)
        {
            _text = text;
            Set(UiNames.Title, TextKeys.Title);
            Set(UiNames.Tagline, TextKeys.Tagline);
            SetButton(UiNames.Play, TextKeys.Play);
            Set(UiNames.UndoName, TextKeys.HelperUndo);
            Set(UiNames.ShuffleName, TextKeys.HelperShuffle);
            Set(UiNames.AddName, TextKeys.HelperAdd);
            Set(UiNames.StuckUndoName, TextKeys.HelperUndo);
            Set(UiNames.StuckAddName, TextKeys.HelperAdd);
            SetButton(UiNames.Next, TextKeys.Next);
            SetButton(UiNames.WonHome, TextKeys.Home);
            Set(UiNames.StuckHint, TextKeys.StuckHint);
            SetButton(UiNames.TryAgain, TextKeys.TryAgain);
            SetButton(UiNames.StuckHome, TextKeys.Home);
            Set(UiNames.PauseTitle, TextKeys.Pause);
            SetButton(UiNames.Resume, TextKeys.Resume);
            SetButton(UiNames.Restart, TextKeys.Restart);
            Set(UiNames.RestartNote, TextKeys.RestartNote);
            SetButton(UiNames.OpenSettings, TextKeys.Settings);
            SetButton(UiNames.PauseHome, TextKeys.Home);
            Set(UiNames.SettingsTitle, TextKeys.Settings);
            SetButton(UiNames.SettingsBack, TextKeys.Back);
            SetButton(UiNames.SpendYes, TextKeys.SpendYes);
            SetButton(UiNames.SpendNo, TextKeys.SpendNo);
            SetButton(UiNames.Language, TextKeys.Language);
            Set(UiNames.OrdersTitle, TextKeys.Orders);
            SetButton(UiNames.Privacy, TextKeys.Privacy);
            Set(UiNames.PrivacyTitle, TextKeys.Privacy);
            Set(UiNames.PrivacyText, TextKeys.PrivacyText);
            SetButton(UiNames.PrivacyAllow, TextKeys.PrivacyAllow);
            SetButton(UiNames.PrivacyDeny, TextKeys.PrivacyDeny);
            SetButton(UiNames.PrivacyBack, TextKeys.Back);
        }

        public void UnderDialog(bool open)
        {
            if (open == _underDialog)
            {
                return;
            }

            _underDialog = open;
            _tip.parent.EnableInClassList(UnderDialogClass, open);
            _root.Q(UiNames.OrderCard).EnableInClassList(UnderDialogClass, open);
        }

        public void ApplyArt(ArtSet art)
        {
            _art = art;
            Image(UiNames.OrdersBadge, art.MixerBadge);
            Image(UiNames.OrderPortrait, art.Cat);
            Image(UiNames.HomeCoinIcon, art.Coin);
            Image(UiNames.GameCoinIcon, art.Coin);
            Image(UiNames.WonCoinIcon, art.Coin);
            Image(UiNames.SpendCoinIcon, art.Coin);
            Image(UiNames.UndoCoin, art.Coin);
            Image(UiNames.ShuffleCoin, art.Coin);
            Image(UiNames.AddCoin, art.Coin);
            Image(UiNames.StuckUndoCoin, art.Coin);
            Image(UiNames.StuckAddCoin, art.Coin);
            Image(UiNames.HomeSettingsIcon, art.Gear);
            Image(UiNames.PauseIcon, art.Pause);
            Image(UiNames.UndoIcon, art.Undo);
            Image(UiNames.ShuffleIcon, art.Shuffle);
            Image(UiNames.AddIcon, art.Add);
            Image(UiNames.StuckUndoIcon, art.Undo);
            Image(UiNames.StuckAddIcon, art.Add);
            Image(UiNames.HomeMascot, art.Cat);
            Image(UiNames.HomeBottle, art.Potion);
            Image(UiNames.HomeHerbsLeft, art.Herbs);
            Image(UiNames.HomeHerbsRight, art.Herbs);
            Image(UiNames.HomeCandle, art.Candle);
            Image(UiNames.TipMascot, art.Cat);
            Image(UiNames.WonMascot, art.Cat);
        }

        public void ShowHome(GameModel model)
        {
            _root.Q<Label>(UiNames.HomeCoins).text = _text.Format(TextKeys.Count, model.Coins);
            _root.Q<Label>(UiNames.HomeLevel).text = _text.Format(TextKeys.Level, model.LevelNumber);
            _root.Q<Label>(UiNames.OrdersLevel).text = model.OrdersNumber == 1
                ? _text.Get(TextKeys.OrdersNote)
                : _text.Format(TextKeys.Level, model.OrdersNumber);
        }

        public void ShowLevel(LevelInfo level)
        {
            _root.Q<Label>(UiNames.LevelTitle).text = level.Visit != null ? _text.Get(level.Visit.Potion) : _text.Format(TextKeys.Level, level.Number);
            VisualElement card = _root.Q(UiNames.OrderCard);
            card.EnableInClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass, level.Visit == null);
            if (level.Visit != null)
            {
                _root.Q<Label>(UiNames.OrderRequest).text = _text.Format(TextKeys.VisitorLine, _text.Get(level.Visit.Visitor), _text.Get(level.Visit.Request));
                if (_art != null)
                {
                    Image(UiNames.OrderPortrait, _art.Portrait(level.Visit.Visitor));
                }
            }

            Label label = _root.Q<Label>(UiNames.LevelLabel);
            label.text = _text.Get(level.Label == LevelLabel.Normal ? TextKeys.LabelNormal : level.Label == LevelLabel.Hard ? TextKeys.LabelHard : TextKeys.LabelVeryHard);
            label.EnableInClassList("hard", level.Label == LevelLabel.Hard);
            label.EnableInClassList("very-hard", level.Label == LevelLabel.VeryHard);
        }

        public void ShowWallet(GameModel model)
        {
            _root.Q<Label>(UiNames.GameCoins).text = _text.Format(TextKeys.Count, model.Coins);
            _root.Q<Label>(UiNames.HomeCoins).text = _text.Format(TextKeys.Count, model.Coins);
            Badge(model, Helper.Undo, UiNames.UndoBadge, UiNames.UndoCount);
            Badge(model, Helper.Shuffle, UiNames.ShuffleBadge, UiNames.ShuffleCount);
            Badge(model, Helper.AddBottle, UiNames.AddBadge, UiNames.AddCount);
            Badge(model, Helper.Undo, null, UiNames.StuckUndoCount);
            Badge(model, Helper.AddBottle, null, UiNames.StuckAddCount);
            Puzzle puzzle = model.Puzzle;
            if (puzzle == null)
            {
                return;
            }

            Available(UiNames.Undo, puzzle.CanUndo);
            Available(UiNames.Shuffle, puzzle.ShuffleAllowed);
            Available(UiNames.AddBottle, puzzle.CanAddBottle);
            Available(UiNames.StuckUndo, puzzle.CanUndo);
            Available(UiNames.StuckAdd, puzzle.CanAddBottle);
        }

        public void ShowWon(LevelWon won, LevelInfo level)
        {
            Visit visit = level?.Visit;
            _root.Q<Label>(UiNames.WonTitle).text = visit != null ? _text.Get(TextKeys.OrderDone) : _text.Format(TextKeys.WonTitle, won.Number);
            Label line = _root.Q<Label>(UiNames.WonText);
            line.EnableInClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass, visit == null);
            if (visit != null)
            {
                line.text = _text.Format(TextKeys.VisitorLine, _text.Get(visit.Visitor), _text.Get(visit.Thanks));
            }

            if (_art != null)
            {
                Image(UiNames.WonMascot, visit != null ? _art.Portrait(visit.Visitor) : _art.Cat);
            }

            _root.Q<Label>(UiNames.WonReward).text = _text.Format(TextKeys.WonReward, won.Reward);
        }

        public void ShowStuck(StuckReason reason)
        {
            _root.Q<Label>(UiNames.StuckTitle).text = _text.Get(reason == StuckReason.NoMoves ? TextKeys.StuckNoMoves : TextKeys.StuckNoWin);
        }

        public void ShowSpend(SpendAsked ask)
        {
            _root.Q<Label>(UiNames.SpendTitle).text = _text.Format(TextKeys.SpendTitle, HelperName(ask.Helper));
            _root.Q<Label>(UiNames.SpendPrice).text = _text.Format(TextKeys.SpendPrice, ask.Price);
            _root.Q<Label>(UiNames.SpendBalance).text = _text.Format(TextKeys.SpendBalance, ask.Before, ask.After);
        }

        public void ShowPrivacy(PrivacyChoice choice)
        {
            var state = _root.Q<Label>(UiNames.PrivacyState);
            state.text = _text.Get(choice == PrivacyChoice.Allow ? TextKeys.PrivacyOn : TextKeys.PrivacyOff);
            state.EnableInClassList(ScreenHost.HiddenClass, choice == PrivacyChoice.Unknown);
        }

        public void ShowPreferences(Preferences preferences)
        {
            SetButton(UiNames.Sound, preferences.Sound ? TextKeys.SoundOn : TextKeys.SoundOff);
            SetButton(UiNames.Symbols, preferences.Symbols ? TextKeys.SymbolsOn : TextKeys.SymbolsOff);
            SetButton(UiNames.Motion, preferences.ShortMotion ? TextKeys.MotionShort : TextKeys.MotionFull);
            SetButton(UiNames.Language, TextKeys.Language);
        }

        private string HelperName(Helper helper)
        {
            return _text.Get(helper == Helper.Undo ? TextKeys.HelperUndo : helper == Helper.Shuffle ? TextKeys.HelperShuffle : TextKeys.HelperAdd);
        }

        public string RefusalText(Refusal reason, int lidColor)
        {
            switch (reason)
            {
                case Refusal.EmptySource:
                    return _text.Get(TextKeys.RefuseEmpty);
                case Refusal.SourceClosed:
                case Refusal.TargetClosed:
                    return _text.Format(TextKeys.RefuseClosed, ColorName(lidColor));
                case Refusal.SourceComplete:
                    return _text.Get(TextKeys.RefuseComplete);
                case Refusal.TargetFull:
                    return _text.Get(TextKeys.RefuseFull);
                case Refusal.ColorMismatch:
                    return _text.Get(TextKeys.RefuseMismatch);
                case Refusal.MixerOnlyPrimaries:
                    return _text.Get(TextKeys.RefuseMixer);
                case Refusal.MixNotNeeded:
                    return _text.Get(TextKeys.RefuseMixNotNeeded);
                case Refusal.VialWrongColor:
                    return _text.Format(TextKeys.RefuseVial, ColorName(lidColor));
                case Refusal.SourceVial:
                    return _text.Get(TextKeys.RefuseVialSource);
                default:
                    return null;
            }
        }

        public string HelperRefusalText(HelperRefused refused)
        {
            switch (refused.Reason)
            {
                case HelperRefusal.NoHistory:
                    return _text.Get(TextKeys.NoHistory);
                case HelperRefusal.AlreadyAdded:
                    return _text.Get(TextKeys.AlreadyAdded);
                case HelperRefusal.NotOnThisLevel:
                    return _text.Get(TextKeys.ShuffleNotHere);
                case HelperRefusal.NotEnoughCoins:
                    return _text.Format(TextKeys.NotEnough, refused.Price, refused.Coins);
                case HelperRefusal.NoLayoutFound:
                    return _text.Get(TextKeys.NoLayout);
                default:
                    return null;
            }
        }

        public string TipText(TipKind tip)
        {
            switch (tip)
            {
                case TipKind.Pour:
                    return _text.Get(TextKeys.TipPour);
                case TipKind.Match:
                    return _text.Get(TextKeys.TipMatch);
                case TipKind.Refusal:
                    return _text.Get(TextKeys.TipRefusal);
                case TipKind.Buffer:
                    return _text.Get(TextKeys.TipBuffer);
                case TipKind.Undo:
                    return _text.Get(TextKeys.TipUndo);
                case TipKind.Helpers:
                    return _text.Get(TextKeys.TipHelpers);
                case TipKind.Hidden:
                    return _text.Get(TextKeys.TipHidden);
                case TipKind.Lid:
                    return _text.Get(TextKeys.TipLid);
                case TipKind.Corked:
                    return _text.Get(TextKeys.TipCorked);
                case TipKind.Mixer:
                    return _text.Get(TextKeys.TipMixer);
                case TipKind.Vial:
                    return _text.Get(TextKeys.TipVial);
                case TipKind.Cauldron:
                    return _text.Get(TextKeys.TipCauldron);
                default:
                    return null;
            }
        }

        public void Notice(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            _notice.text = text;
            _notice.RemoveFromClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            _tip.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            _noticeLeft = _noticeSeconds;
        }

        public void Tip(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            _tipText.text = text;
            _tipLeft = _tipSeconds;
            if (_noticeLeft <= 0f)
            {
                _tip.RemoveFromClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            }
        }

        public void ClearMessages()
        {
            _noticeLeft = 0f;
            _tipLeft = 0f;
            _notice.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
            _tip.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
        }

        public void Update(float dt)
        {
            if (_noticeLeft > 0f)
            {
                _noticeLeft -= dt;
                if (_noticeLeft <= 0f)
                {
                    _notice.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
                    if (_tipLeft > 0f)
                    {
                        _tip.RemoveFromClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
                    }
                }
            }

            if (_tipLeft > 0f)
            {
                _tipLeft -= dt;
                if (_tipLeft <= 0f)
                {
                    _tip.AddToClassList(LiquidSort.Foundation.Unity.ScreenHost.HiddenClass);
                }
            }
        }

        private string ColorName(int color)
        {
            switch (color)
            {
                case 0:
                    return _text.Get(TextKeys.Color0);
                case 1:
                    return _text.Get(TextKeys.Color1);
                case 2:
                    return _text.Get(TextKeys.Color2);
                case 3:
                    return _text.Get(TextKeys.Color3);
                case 4:
                    return _text.Get(TextKeys.Color4);
                case 5:
                    return _text.Get(TextKeys.Color5);
                case 6:
                    return _text.Get(TextKeys.Color6);
                case 7:
                    return _text.Get(TextKeys.Color7);
                case 8:
                    return _text.Get(TextKeys.Color8);
                default:
                    return _text.Get(TextKeys.Color9);
            }
        }

        private void Badge(GameModel model, Helper helper, string badgeName, string countName)
        {
            int stock = model.Stock(helper);
            Label count = _root.Q<Label>(countName);
            count.text = _text.Format(TextKeys.Count, stock > 0 ? stock : model.Price(helper));
            VisualElement badge = badgeName != null ? _root.Q(badgeName) : count.parent;
            badge.EnableInClassList("price", stock == 0);
        }

        private void Available(string name, bool available)
        {
            _root.Q(name).EnableInClassList("unavailable", !available);
        }

        private void Set(string name, string key)
        {
            _root.Q<Label>(name).text = _text.Get(key);
        }

        private void SetButton(string name, string key)
        {
            _root.Q<Button>(name).text = _text.Get(key);
        }

        private void Image(string name, Sprite sprite)
        {
            VisualElement element = _root.Q(name);
            if (sprite != null)
            {
                element.style.backgroundImage = new StyleBackground(sprite);
            }
        }
    }
}
