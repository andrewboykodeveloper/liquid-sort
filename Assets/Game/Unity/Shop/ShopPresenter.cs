using System;
using System.Globalization;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    internal sealed class ShopPresenter
    {
        private const float Settled = 30f;
        private const string Space = " ";

        private readonly PathPresenter _path;
        private readonly ShopFlow _flow;
        private readonly ShopStage _stage;
        private readonly ShopCast _cast = new ShopCast();
        private readonly ShopBoard _board;
        private readonly MapPresenter _map;
        private readonly VisualElement _layer;
        private readonly Sprite _star;
        private readonly VisualElement _cardWho;
        private readonly Label _cardTitle;
        private readonly VisualElement _cardPotion;
        private readonly Label _cardPotionName;
        private readonly Label _cardGoal;
        private readonly VisualElement[] _cardEssences;
        private readonly Label _cardArrow;
        private readonly VisualElement _cardCauldron;
        private ShopScenes.Guest _guest;
        private ShopLayer _speaker;
        private Move _left;
        private Move _right;
        private Move _main;
        private Move _second;
        private Move _first;
        private Move _beat;
        private bool _covers;
        private bool _alertShown;
        private bool _mapShown;
        private int _recordShown = -1;
        private int _noteShown = -1;
        private Localization _textShown;

        public ShopPresenter(PathPresenter path, VisualElement root, ShopTimes times)
        {
            _path = path;
            PotionCourse course = path._course;
            _flow = new ShopFlow(course, course.History, course.Visits, new PathShopActions(path), times.Door, times.Counter, times.Handover);
            Sprite soft = path._made.Keep(Shapes.Disc(0.5f));
            _layer = root.Q(UiNames.Shop);
            VisualElement stage = root.Q(UiNames.ShopStage);
            _stage = new ShopStage(stage, ShopStage.Slots(stage), path._content.Sprite, soft);
            _board = new ShopBoard(root);
            _map = new MapPresenter(path, _flow, root, soft);
            _star = path._content.Sprite(ArtKeys.RatingStar);
            _cardWho = root.Q(UiNames.ShopCardWho);
            _cardTitle = root.Q<Label>(UiNames.ShopCardTitle);
            _cardPotion = root.Q(UiNames.ShopCardPotion);
            _cardPotionName = root.Q<Label>(UiNames.ShopCardPotionName);
            _cardGoal = root.Q<Label>(UiNames.ShopCardGoal);
            _cardEssences = new[] { root.Q(UiNames.ShopCardEssence0), root.Q(UiNames.ShopCardEssence1), root.Q(UiNames.ShopCardEssence2) };
            _cardArrow = root.Q<Label>(UiNames.ShopCardArrow);
            _cardCauldron = root.Q(UiNames.ShopCardCauldron);
            OrderPresenter.Picture(_cardCauldron, path._content.Sprite(ArtKeys.RitualCauldron));
            _flow.SceneChanged += OnScene;
            _layer.AddToClassList(ScreenHost.HiddenClass);
        }

        private enum Move
        {
            None,
            Home,
            Skip,
            Map,
            StoryNext,
            EnterShop,
            Help,
            Talk,
            SkipVisit,
            ToShop,
            Details,
            CloseDetails,
            LeaveCard,
            Accept,
            BackToRequest,
            Continue,
            SkipHandover,
            Again,
            NextGuest,
        }

        public bool Covers => _covers;

        public ShopScene Scene => _flow.Scene;

        public bool MapOpen => _flow.MapOpen;

        internal static bool Feminine(string who)
        {
            return who == TextKeys.OrderWhoGreta || who == TextKeys.OrderWhoRedcap;
        }

        internal static string PotionName(OrderPotion potion)
        {
            switch (potion)
            {
                case OrderPotion.Love:
                    return TextKeys.PotionLove;
                case OrderPotion.Heal:
                    return TextKeys.PotionHunter;
                case OrderPotion.Silver:
                    return TextKeys.PotionStranger;
                default:
                    return TextKeys.PotionWarm;
            }
        }

        public void Wire(Wiring wiring)
        {
            Click(wiring, UiNames.ShopLeft, () => Do(_left));
            Click(wiring, UiNames.ShopRight, () => Do(_right));
            Click(wiring, UiNames.ShopMain, () => Do(_main));
            Click(wiring, UiNames.ShopSecond, () => Do(_second));
            Click(wiring, UiNames.ShopFirst, () => Do(_first));
            Click(wiring, UiNames.ShopBeat, () => Do(_beat));
            Click(wiring, UiNames.ShopAlertRetry, () =>
            {
                bool saved = _flow.TryRetryHistory();
                _path.Log(saved ? "shop: the history written" : "shop: the history still not written");
            });
            _map.Wire((name, move) => Click(wiring, name, () =>
            {
                bool taken = move();
                _path.Log("map " + name + (taken ? string.Empty : ", not taken"));
            }));
        }

        public void Entered()
        {
            _flow.Entered();
        }

        public void Left()
        {
            Cover(false);
        }

        public void Fit(float x, float y, float width, float height, float scale)
        {
            _board.Fit(x, y, width, height, scale);
            _map.Fit(x, y, width, height, scale);
        }

        public void ApplyTexts()
        {
            _textShown = null;
        }

        public bool Back()
        {
            if (!_covers)
            {
                return false;
            }

            bool taken = _flow.Back();
            _path.Log("shop back");
            return taken;
        }

        public void Describe(System.Text.StringBuilder line)
        {
            if (_covers)
            {
                line.Append("; shop ").Append(_flow.Scene);
                if (_flow.MapOpen)
                {
                    line.Append(" + map");
                }
            }
        }

        public void Tick(float dt)
        {
            if (!_path.InApp)
            {
                Cover(false);
                return;
            }

            _flow.Tick(dt);
            bool covers = _flow.Scene != ShopScene.None && !Blocked();
            Cover(covers);
            if (!covers)
            {
                return;
            }

            if (!ReferenceEquals(_textShown, _path._ui.Text) || _alertShown != (_flow.Scene == ShopScene.Result && _flow.HistoryFailed))
            {
                OnScene(_flow.Scene);
            }

            if (_mapShown != _flow.MapOpen || _recordShown != _flow.RecordNode || _noteShown != _flow.NoteNode)
            {
                _mapShown = _flow.MapOpen;
                _recordShown = _flow.RecordNode;
                _noteShown = _flow.NoteNode;
                _map.Show();
            }

            bool shortMotion = _path._game.Preferences.ShortMotion;
            float time = shortMotion ? Settled : _flow.Time;
            if (_stage.Place(time))
            {
                Vector2? speaker = _speaker != null ? _board.OnBoard(_stage.ToStage(_stage.HeadOf(_speaker, time))) : (Vector2?)null;
                Vector2? hero = _cast.Hero != null ? _board.OnBoard(_stage.ToStage(_stage.HeadOf(_cast.Hero, time))) : (Vector2?)null;
                _board.Animate(time, speaker, hero);
            }

            _map.Tick(dt, shortMotion);
        }

        private bool Blocked()
        {
            PotionCourse course = _path._course;
            return course.Order.SaveFailed || course.First.SaveFailed || course.Second.SaveFailed || course.Third.SaveFailed;
        }

        private void Cover(bool covers)
        {
            if (covers == _covers)
            {
                return;
            }

            _covers = covers;
            _layer.EnableInClassList(ScreenHost.HiddenClass, !covers);
            if (!covers)
            {
                _mapShown = false;
                _recordShown = -1;
                _noteShown = -1;
                _map.Show();
            }
        }

        private void Click(Wiring wiring, string name, Action action)
        {
            wiring.Click(name, () =>
            {
                action();
                _path.DropFocus();
            });
        }

        private void OnScene(ShopScene scene)
        {
            OrderCard card = _path._course.Order.Card;
            _guest = !_flow.Staged ? ShopScenes.Guest.None : card.Number == 0 ? ShopScenes.Guest.Tobias : ShopScenes.Guest.Greta;
            ShopScenes.Compose(_stage, _cast, scene, _guest);
            _board.Reset();
            _board.Scrim(scene == ShopScene.Details);
            _left = Move.None;
            _right = Move.None;
            _main = Move.None;
            _second = Move.None;
            _first = Move.None;
            _beat = Move.None;
            _speaker = null;
            _alertShown = false;
            _noteShown = -2;
            Localization text = _path._ui.Text;
            _textShown = text;
            bool greta = _guest == ShopScenes.Guest.Greta;
            switch (scene)
            {
                case ShopScene.ArrivalLetter:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Skip, text.Get(TextKeys.PotionSkip));
                    _board.Letter(text.Get(TextKeys.PotionLetterTitle), text.Get(TextKeys.PotionLetter0), text.Get(TextKeys.PotionLetter1), text.Get(TextKeys.PotionLetter2));
                    _board.LetterIn.Hold(0f).Key(0.5f, 0f).Key(0.9f, 1f);
                    Main(Move.StoryNext, text.Get(TextKeys.PotionNext));
                    break;
                case ShopScene.ArrivalDoor:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Skip, text.Get(TextKeys.PotionSkip));
                    Say(_cast.Cat, text.Get(TextKeys.EntryJasper), false, text.Get(TextKeys.PotionSpeech2) + Space + text.Get(TextKeys.PotionSpeech3), 0.9f, 2.6f);
                    Main(Move.EnterShop, text.Get(TextKeys.PotionEnter));
                    break;
                case ShopScene.ArrivalInside:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Skip, text.Get(TextKeys.PotionSkip));
                    Say(_cast.Cat, text.Get(TextKeys.EntryJasper), false, text.Get(TextKeys.PotionSpeech4), 0.7f, 2.2f);
                    Main(Move.Help, text.Get(TextKeys.PotionHelpJasper));
                    break;
                case ShopScene.Knock:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Map, text.Get(TextKeys.ShopMap));
                    _board.Chip(text.Get(TextKeys.ShopKnock), true);
                    _board.ChipIn.Hold(0f).Key(0.7f, 0f).Key(1f, 1f);
                    Main(Move.Talk, text.Get(TextKeys.ShopTalk));
                    break;
                case ShopScene.Door:
                case ShopScene.Counter:
                    Right(Move.SkipVisit, text.Get(TextKeys.PotionSkip));
                    _beat = Move.SkipVisit;
                    _board.ShowBeat();
                    break;
                case ShopScene.Request:
                    Left(Move.ToShop, text.Get(TextKeys.ShopToShop));
                    Say(_cast.Guest, text.Get(card.Who), greta, text.Get(card.Request), 0.2f, greta ? 1.9f : 2.4f);
                    _board.Reply(text.Get(greta ? TextKeys.ShopReplyGreta : TextKeys.ShopReplyTobias));
                    _board.ReplyIn.Hold(0f).Key(greta ? 2.05f : 2.55f, 0f).Key(greta ? 2.25f : 2.75f, 1f);
                    Pair(Move.Details, text.Get(TextKeys.ShopDetails), Move.Accept, text.Get(TextKeys.OrderAccept));
                    break;
                case ShopScene.Details:
                    Left(Move.LeaveCard, text.Get(TextKeys.ShopToShop));
                    ShowCard(card, text);
                    Pair(Move.CloseDetails, text.Get(TextKeys.PotionMixesClose), Move.Accept, text.Get(TextKeys.OrderAccept));
                    break;
                case ShopScene.Waiting:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Map, text.Get(TextKeys.ShopMap));
                    _board.Chip(text.Format(TextKeys.ShopWaits, text.Get(card.Who)), false);
                    Main(Move.BackToRequest, text.Get(TextKeys.ShopBackToRequest));
                    break;
                case ShopScene.Underway:
                    Left(Move.Home, text.Get(TextKeys.EntryBack));
                    Right(Move.Map, text.Get(TextKeys.ShopMap));
                    int brew = Math.Min(_path._course.Order.BatchIndex + 1, PotionOrder.BatchCount);
                    _board.Chip(text.Format(TextKeys.ShopBrewChip, text.Get(card.Heading), brew), false);
                    Main(Move.Continue, text.Get(TextKeys.ShopContinue));
                    break;
                case ShopScene.Handover:
                    Say(_cast.Guest, text.Get(card.Who), greta, text.Get(card.Thanks), 1.45f, 2.5f);
                    _beat = Move.SkipHandover;
                    _board.ShowBeat();
                    break;
                case ShopScene.Result:
                    ShowResult(card, text);

                    Say(_cast.Guest, text.Get(card.Who), greta, text.Get(card.Thanks), 0f, 0f);
                    if (_cast.Guest == null)
                    {
                        _board.Portrait(_path._orders.VisitorArt(card.Visitor));
                    }

                    break;
            }

            _path.Log("shop shows " + scene);
        }

        private void ShowResult(OrderCard card, Localization text)
        {
            PotionOrder order = _path._course.Order;
            Left(Move.Home, text.Get(TextKeys.EntryBack));
            Right(Move.Again, text.Get(TextKeys.PotionAgain));
            string score = order.Rated ? text.Format(TextKeys.ShopScore, order.TotalStars, PotionOrder.MaxStars * PotionOrder.BatchCount) : string.Empty;
            _board.Result(_path._orders.OrderPotionArt(card.Potion), text.Get(TextKeys.OrderComplete), order.Rated ? _star : null, score);
            _board.ResultIn.Hold(0f).Key(0.25f, 1f);
            bool woman = Feminine(OrderBook.WhoAt(card.Number + 1));
            Pair(Move.Map, text.Get(TextKeys.ShopMap), Move.NextGuest, text.Get(woman ? TextKeys.ShopNextGuestF : TextKeys.ShopNextGuestM));
            _alertShown = _flow.HistoryFailed;
            if (_alertShown)
            {
                _board.Alert(text.Get(TextKeys.ShopHistoryFailed), text.Get(TextKeys.PotionSaveRetry));
            }
        }

        private void ShowCard(OrderCard card, Localization text)
        {
            _board.Card();
            OrderPresenter.Picture(_cardWho, _path._orders.VisitorArt(card.Visitor));
            OrderPresenter.Picture(_cardPotion, _path._orders.OrderPotionArt(card.Potion));
            _cardTitle.text = text.Get(card.Heading);
            _cardPotionName.text = text.Get(PotionName(card.Potion));
            _cardGoal.text = text.Get(TextKeys.ShopGoal);
            _cardArrow.text = text.Get(TextKeys.PotionMixArrow);
            for (int i = 0; i < _cardEssences.Length; i++)
            {
                OrderPresenter.Picture(_cardEssences[i], _path._orders.EssenceArt(card.Brews[i].Essence));
            }
        }

        private void Say(ShopLayer speaker, string name, bool wood, string words, float typed, float done)
        {
            _speaker = speaker;
            _board.Say(name, wood, words);
            if (done <= 0f)
            {
                return;
            }

            _board.SayIn.Hold(0f).Key(Math.Max(0f, typed - 0.2f), 0f).Key(typed, 1f);
            _board.SayTyped.Hold(0f).Key(typed, 0f).Key(done, 1f);
        }

        private void Left(Move move, string words)
        {
            _left = move;
            ShopBoard.Button(_board.Left, _board.LeftLabel, words);
        }

        private void Right(Move move, string words)
        {
            _right = move;
            ShopBoard.Button(_board.Right, _board.RightLabel, words);
        }

        private void Main(Move move, string words)
        {
            _main = move;
            ShopBoard.Button(_board.Main, _board.MainLabel, words);
        }

        private void Pair(Move second, string secondWords, Move first, string firstWords)
        {
            _second = second;
            _first = first;
            ShopBoard.Button(_board.Second, _board.SecondLabel, secondWords);
            ShopBoard.Button(_board.First, _board.FirstLabel, firstWords);
        }

        private void Do(Move move)
        {
            bool taken;
            switch (move)
            {
                case Move.Home:
                    taken = _flow.TryHome();
                    break;
                case Move.Skip:
                    taken = _flow.TrySkipStory();
                    break;
                case Move.Map:
                    taken = _flow.TryOpenMap();
                    break;
                case Move.StoryNext:
                    taken = _flow.TryStoryNext();
                    break;
                case Move.EnterShop:
                    taken = _flow.TryEnterShop();
                    break;
                case Move.Help:
                    taken = _flow.TryHelp();
                    break;
                case Move.Talk:
                    taken = _flow.TryTalk();
                    break;
                case Move.SkipVisit:
                    taken = _flow.TrySkipVisit();
                    break;
                case Move.ToShop:
                    taken = _flow.TryLeaveRequest();
                    break;
                case Move.Details:
                    taken = _flow.TryDetails();
                    break;
                case Move.CloseDetails:
                    taken = _flow.TryCloseDetails();
                    break;
                case Move.LeaveCard:
                    taken = _flow.TryLeaveCard();
                    break;
                case Move.Accept:
                    taken = _flow.TryAccept();
                    break;
                case Move.BackToRequest:
                    taken = _flow.TryReturnToRequest();
                    break;
                case Move.Continue:
                    taken = _flow.TryContinue();
                    break;
                case Move.SkipHandover:
                    taken = _flow.TrySkipHandover();
                    break;
                case Move.Again:
                    taken = _flow.TryAgain();
                    break;
                case Move.NextGuest:
                    taken = _flow.TryNextGuest();
                    break;
                default:
                    return;
            }

            _path.Log(string.Format(CultureInfo.InvariantCulture, "shop {0}{1}", move, taken ? string.Empty : ", not taken"));
        }
    }
}
