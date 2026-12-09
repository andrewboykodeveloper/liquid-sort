using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class OrderPresenter
    {
        private readonly PathPresenter _path;

        public OrderPresenter(PathPresenter path)
        {
            _path = path;
        }

        internal const string VisitorClass = "potion-card-visitor";
        private const string RibbonedClass = "potion-card-ribboned";
        private const string RibbonNewClass = "potion-ribbon--new";
        private const string NovelClass = "potion-card-novel";
        internal const string OrderAlertClass = "potion-card-order-alert";
        internal const string NextChipClass = "potion-order-next";
        internal const string InChipClass = "potion-order-in";
        private const string TrackDoneClass = "ov-track-done";
        private const string TrackNowClass = "ov-track-now";
        private const string SpentClass = "ov-spent";
        private const string MedalOnClass = "ov-medal-on";
        private const string LongTitleClass = "ov-title-long";

        private const int LongTitle = 14;

        private const float HintHandPause = 0.9f;

        private const float DoneTime = 2.2f;
        private const float ShortDoneTime = 0.9f;
        private const float DoneBannerAt = 0.15f;
        private const float DoneSealAt = 0.45f;

        private const float BatchRise = 0.45f;
        private const float StarsFrom = 0.6f;
        private const float StarEvery = 0.4f;

        private const float ResultSealAt = 0.3f;
        private const float ResultStarsFrom = 0.8f;
        private const float ResultStarEvery = 0.35f;

        private const float ShadeBeyond = 1000f;

        private const float HintsOutTime = 2.5f;

        private static readonly string[] GoalChips = { UiNames.PotionOrderChip0, UiNames.PotionOrderChip1, UiNames.PotionOrderChip2, UiNames.PotionOrderChip3 };
        private static readonly string[] TrackSlots = { UiNames.PotionOrderTrack0, UiNames.PotionOrderTrack1, UiNames.PotionOrderTrack2 };
        private static readonly string[] TrackIcons = { UiNames.PotionOrderTrack0Icon, UiNames.PotionOrderTrack1Icon, UiNames.PotionOrderTrack2Icon };
        private static readonly string[] TrackNumbers = { UiNames.PotionOrderTrack0Number, UiNames.PotionOrderTrack1Number, UiNames.PotionOrderTrack2Number };
        private static readonly string[] BatchSlots = { UiNames.PotionBatchSlot0, UiNames.PotionBatchSlot1, UiNames.PotionBatchSlot2 };
        private static readonly string[] BatchSlotIcons = { UiNames.PotionBatchSlot0Icon, UiNames.PotionBatchSlot1Icon, UiNames.PotionBatchSlot2Icon };
        private static readonly string[] ResultSlots = { UiNames.PotionResultSlot0, UiNames.PotionResultSlot1, UiNames.PotionResultSlot2 };
        private static readonly string[] ResultSlotIcons = { UiNames.PotionResultSlot0Icon, UiNames.PotionResultSlot1Icon, UiNames.PotionResultSlot2Icon };
        private static readonly string[] BatchMedals = { UiNames.PotionBatchStar0, UiNames.PotionBatchStar1, UiNames.PotionBatchStar2 };
        private static readonly string[] BatchMedalStars = { UiNames.PotionBatchStar0Image, UiNames.PotionBatchStar1Image, UiNames.PotionBatchStar2Image };
        private static readonly string[] ResultMedals = { UiNames.PotionResultStar0, UiNames.PotionResultStar1, UiNames.PotionResultStar2 };
        private static readonly string[] ResultMedalStars = { UiNames.PotionResultStar0Image, UiNames.PotionResultStar1Image, UiNames.PotionResultStar2Image };
        private static readonly string[] OrderMixRows = { UiNames.PotionOrderMix0, UiNames.PotionOrderMix1, UiNames.PotionOrderMix2 };
        private static readonly string[] OrderMixNameLabels = { UiNames.PotionOrderMix0Name, UiNames.PotionOrderMix1Name, UiNames.PotionOrderMix2Name };
        private static readonly string[][] OrderMixChips =
        {
            new[] { UiNames.PotionOrderMix0A, UiNames.PotionOrderMix0B, UiNames.PotionOrderMix0C },
            new[] { UiNames.PotionOrderMix1A, UiNames.PotionOrderMix1B, UiNames.PotionOrderMix1C },
            new[] { UiNames.PotionOrderMix2A, UiNames.PotionOrderMix2B, UiNames.PotionOrderMix2C },
        };

        private static readonly Color Shade = new Color(0.02f, 0.04f, 0.03f, 0.55f);
        internal static readonly Color Candle = new Color(1f, 0.77f, 0.43f, 1f);
        internal static readonly Color Gold = new Color(1f, 0.88f, 0.58f, 1f);
        internal static readonly Color Ember = new Color(1f, 0.62f, 0.28f, 1f);
        internal static readonly Color RuneAmber = new Color(0.906f, 0.725f, 0.404f, 1f);
        private static readonly Color Firefly = new Color(0.86f, 0.98f, 0.66f, 1f);

        internal PathPresenter.Field _orderField;
        internal VisualElement _batchBoard;
        internal VisualElement _ritualBoard;
        internal VisualElement _resultBoard;
        internal VisualElement _orderSheet;
        private VisualElement _orderNotice;
        private VisualElement _forecastLine;
        private Button _orderMixes;
        private Button _orderUndo;
        private Button _orderHint;

        private const int DeadEndPositions = 4000;
        private const string DeadEndNotice = "dead end";
        private string _orderSpotKey = string.Empty;
        internal bool _coachDismissed;
        private Button _orderPause;
        private Label _hintCount;
        internal VisualElement[] _goalChips;
        private VisualElement[] _trackSlots;
        private VisualElement[] _batchSlots;
        private VisualElement[] _resultSlots;
        private VisualElement[] _batchMedals;
        private VisualElement[] _resultMedals;
        private VisualElement _done;
        private VisualElement _doneCard;
        private VisualElement _doneSeal;
        private VisualElement _batchVial;
        private VisualElement _resultSeal;
        private VisualElement _resultGlow;
        private VisualElement _resultStarsRow;
        private VisualElement _pause;
        internal VisualElement _pauseBoard;
        private Button _pauseRestart;
        private VisualElement _pauseNote;
        internal SpriteRenderer _refusedPlate;
        internal Sprite _jasper;
        internal Sprite _visitor;

        private Sprite _fogIcon;
        private Sprite _sealIcon;
        private Sprite[] _essences;
        internal Sprite _orderBrew;

        private string _orderOnScreens;
        internal Sprite _cauldronArt;

        internal Texture2D _dotTexture;
        internal Texture2D _emberTexture;
        internal Texture2D _glintTexture;
        internal Texture2D _bubbleTexture;
        internal Texture2D _raysTexture;
        private VisualElement _doneGlow;
        private VisualElement _doneRays;
        private VisualElement _doneSlant;
        private Wreath _doneCircle;
        private Motes _doneEmbers;
        private Motes _doneGlints;
        private VisualElement _batchGlow;
        private VisualElement _batchRays;
        private VisualElement _batchSlant;
        private Wreath _batchCircle;
        private Motes _batchEmbers;
        private Motes _batchGlints;
        private Motes _batchSparks;
        private Motes _resultFireflies;
        private Motes _resultSparks;

        private string _orderShown;
        private string _noticeShown;
        private int _hintPlayed = -1;
        private int _hintVesselPlayed = -1;

        private float _hintHandGone;
        private float _hintsOut;
        internal bool _pauseShown;

        private bool _splashWaiting;
        private int _splashTo = -1;
        private int _splashColor;
        private bool _splashFilled;

        private float _doneTime = -1f;
        private int _donePlayed = -1;
        private bool _doneStamped;
        private Vector2 _doneAt;

        private bool _fieldPourWaits;
        private PourResult _fieldPour;
        private FreeField _fieldPourOwner;

        private float _batchTime;
        private int _batchStars;
        private int _batchLit;
        private float _resultTime;
        private int _resultStars;
        private int _resultLit;
        private bool _resultStamped;

        public void OrderHint()
        {
            if (!FieldTakes())
            {
                return;
            }

            PotionOrder order = _path._course.Order;
            HintAnswer answer = order.Hint();
            if (answer == HintAnswer.NoneLeft)
            {
                _hintsOut = HintsOutTime;
                _path._audio.Play(Sounds.Nope);
                _path.Log("no hints left");
                return;
            }

            Move move = order.Field.HintMove;
            _path.Log(answer == HintAnswer.Shown ? string.Format(CultureInfo.InvariantCulture, "hint {0} to {1}, {2} left", move.From, move.To, order.HintsLeft) : "no hint");
        }

        public void OrderUndo()
        {
            if (!FieldTakes())
            {
                return;
            }

            bool undone = _path._course.Order.Undo();
            _path.Log(undone ? "undo" : "undo: nothing to take back");
        }

        public void OrderPause()
        {
            PathPresenter.Field lesson = _path.FieldOf(_path._face);
            if (!_path.Ready() || _pauseShown || (_path._face != PathPresenter.Face.OrderField && _path._face != PathPresenter.Face.OrderRitual && lesson == null))
            {
                return;
            }

            if (lesson != null)
            {
                if ((_path._board != null && _path._board.Busy) || lesson.Host.Lesson.Moving || lesson.Host.SaveFailed)
                {
                    return;
                }

                _path.CloseMixes(false);
                _path.StopHand(lesson);
                _pauseRestart.EnableInClassList(ScreenHost.HiddenClass, true);
                _pauseNote.EnableInClassList(ScreenHost.HiddenClass, true);
                _pauseShown = true;
                _pause.RemoveFromClassList(ScreenHost.HiddenClass);
                _path.Log("pause");
                return;
            }

            PotionOrder order = _path._course.Order;
            if (_path._face == PathPresenter.Face.OrderField && (!order.OnField || order.SaveFailed || (_path._board != null && _path._board.Busy)))
            {
                return;
            }

            if (_path._face == PathPresenter.Face.OrderRitual && (OrderBusy() || _path._ritual._dragIndex >= 0 || order.SaveFailed))
            {
                return;
            }

            _path.CloseMixes(false);
            _path.StopHand(_orderField);
            _path._ritual.DropOrderGesture();
            bool onField = _path._face == PathPresenter.Face.OrderField;
            _pauseRestart.EnableInClassList(ScreenHost.HiddenClass, !onField);
            _pauseNote.EnableInClassList(ScreenHost.HiddenClass, !onField);
            _pauseShown = true;
            _pause.RemoveFromClassList(ScreenHost.HiddenClass);
            _path.Log("pause");
        }

        public void PauseResume()
        {
            if (_pauseShown)
            {
                HidePause();
                _path.Log("resume");
            }
        }

        public void PauseRestart()
        {
            if (!_pauseShown || _path._face != PathPresenter.Face.OrderField)
            {
                return;
            }

            HidePause();
            _path._course.Order.RestartBrew();
            _path.Log("brew restarted");
        }

        public void PauseHome()
        {
            if (!_pauseShown)
            {
                return;
            }

            HidePause();
            _path.Home();
        }

        public void BatchMain()
        {
            if (!_path.Ready() || _path._face != PathPresenter.Face.OrderBatch)
            {
                return;
            }

            bool last = _path._course.Order.BatchIndex >= PotionOrder.BatchCount - 1;
            _path._course.Order.Next();
            _path.Log(last ? "to the cauldron" : "next brew");
        }

        public void ResultNext()
        {
            if (!_path.Ready() || _path._face != PathPresenter.Face.OrderResult)
            {
                return;
            }

            _path._course.Order.NextOrder();
            _path.Log("the next order: " + _path._course.Order.Card.OrderId);
        }

        public void ResultMain()
        {
            if (_path.Ready() && _path._face == PathPresenter.Face.OrderResult)
            {
                _path.Home();
            }
        }

        public void ResultAgain()
        {
            if (!_path.Ready() || _path._face != PathPresenter.Face.OrderResult)
            {
                return;
            }

            _path._course.Order.Replay();
            _path.Log("the order brewed again");
        }

        internal void InitOrder(VisualElement root, PotionCourse course)
        {
            _orderField = new PathPresenter.Field
            {
                Name = "O",
                Board = root.Q(UiNames.PotionOrderBoard),
                Words = root.Q<Label>(UiNames.PotionOrderInstruction),
                Hand = root.Q(UiNames.PotionOrderHand),
                Ring = root.Q(UiNames.PotionOrderRing),
                Spec = PotionLayoutSpec.Order,
            };
            _batchBoard = root.Q(UiNames.PotionBatchBoard);
            _ritualBoard = root.Q(UiNames.PotionRitualBoard);
            _resultBoard = root.Q(UiNames.PotionResultBoard);
            _orderSheet = root.Q(UiNames.PotionOrderSheet);
            _orderNotice = root.Q(UiNames.PotionOrderNotice);
            _forecastLine = root.Q(UiNames.PotionOrderForecast);
            _orderMixes = root.Q<Button>(UiNames.PotionOrderMixes);
            _orderUndo = root.Q<Button>(UiNames.PotionOrderUndo);
            _orderHint = root.Q<Button>(UiNames.PotionOrderHint);
            _orderPause = root.Q<Button>(UiNames.PotionOrderPause);
            _hintCount = root.Q<Label>(UiNames.PotionOrderHintCount);
            _goalChips = Query(root, GoalChips);
            _trackSlots = Query(root, TrackSlots);
            _batchSlots = Query(root, BatchSlots);
            _resultSlots = Query(root, ResultSlots);
            _batchMedals = Query(root, BatchMedals);
            _resultMedals = Query(root, ResultMedals);
            _done = root.Q(UiNames.PotionOrderDone);
            _doneCard = _done.Q(className: "ov-done-card");
            _doneSeal = root.Q(UiNames.PotionOrderDoneSeal);
            _batchVial = root.Q(UiNames.PotionBatchVial);
            _resultSeal = root.Q(UiNames.PotionResultSeal);
            _resultGlow = root.Q(UiNames.PotionResultGlow);
            _resultStarsRow = root.Q(UiNames.PotionResultStars);
            _pause = root.Q(UiNames.PotionPause);
            _pauseBoard = root.Q(UiNames.PotionPauseBoard);
            _pauseRestart = root.Q<Button>(UiNames.PotionPauseRestart);
            _pauseNote = root.Q(UiNames.PotionPauseNote);

            _jasper = _path._content.Sprite(ArtKeys.Cat);
            _essences = new Sprite[PotionOrder.BatchCount];
            _cauldronArt = _path._content.Sprite(ArtKeys.RitualCauldron);
            Sprite star = _path._content.Sprite(ArtKeys.RatingStar);
            Sprite seal = _path._content.Sprite(ArtKeys.WaxSeal);
            Picture(root.Q(UiNames.PotionOrderPauseIcon), _path._content.Sprite(ArtKeys.IconPause));
            Picture(root.Q(UiNames.PotionRitualPauseIcon), _path._content.Sprite(ArtKeys.IconPause));
            Picture(root.Q(UiNames.PotionOrderUndoIcon), _path._content.Sprite(ArtKeys.IconUndo));
            Picture(root.Q(UiNames.PotionOrderHintIcon), _path._content.Sprite(ArtKeys.Question));
            Picture(root.Q(UiNames.PotionOrderMixesIcon), _path._content.Sprite(ArtKeys.Cauldron));
            Picture(root.Q(UiNames.PotionOrderJasper), _jasper);
            Picture(root.Q(UiNames.PotionRitualJasper), _jasper);
            Picture(_doneSeal, seal);

            Sprite pause = _path._content.Sprite(ArtKeys.IconPause);
            Sprite undo = _path._content.Sprite(ArtKeys.IconUndo);
            Sprite question = _path._content.Sprite(ArtKeys.Question);
            Sprite mixes = _path._content.Sprite(ArtKeys.Cauldron);
            Sprite potion = _path._content.Sprite(ArtKeys.Potion);
            foreach (string name in new[] { UiNames.PotionLessonPauseIcon, UiNames.PotionBottlePauseIcon, UiNames.PotionCauldronPauseIcon })
            {
                Picture(root.Q(name), pause);
            }

            foreach (string name in new[] { UiNames.PotionLessonUndoIcon, UiNames.PotionBottleUndoIcon, UiNames.PotionCauldronUndoIcon })
            {
                Picture(root.Q(name), undo);
            }

            foreach (string name in new[] { UiNames.PotionHelpIcon, UiNames.PotionBottleHelpIcon, UiNames.PotionCauldronHelpIcon })
            {
                Picture(root.Q(name), question);
            }

            foreach (string name in new[] { UiNames.PotionLessonMixesIcon, UiNames.PotionBottleMixesIcon, UiNames.PotionCauldronMixesIcon })
            {
                Picture(root.Q(name), mixes);
            }

            foreach (string name in new[] { UiNames.PotionLessonJasper, UiNames.PotionBottleJasper, UiNames.PotionCauldronJasper, UiNames.PotionCauldronTipJasper, UiNames.PotionCoachJasper })
            {
                Picture(root.Q(name), _jasper);
            }

            foreach (string name in new[] { UiNames.PotionLessonTrack0Icon, UiNames.PotionLessonTrack1Icon, UiNames.PotionLessonTrack2Icon, UiNames.PotionBottleTrack0Icon, UiNames.PotionBottleTrack1Icon, UiNames.PotionBottleTrack2Icon, UiNames.PotionCauldronTrack0Icon, UiNames.PotionCauldronTrack1Icon, UiNames.PotionCauldronTrack2Icon })
            {
                Picture(root.Q(name), potion);
            }

            foreach (string name in new[] { UiNames.PotionLessonUndo, UiNames.PotionBottleUndo, UiNames.PotionCauldronUndo, UiNames.PotionLessonMixes })
            {
                root.Q<Button>(name).SetEnabled(false);
            }
            Picture(_resultSeal, seal);
            foreach (string name in BatchMedalStars)
            {
                Picture(root.Q(name), star);
            }

            foreach (string name in ResultMedalStars)
            {
                Picture(root.Q(name), star);
            }

            _dotTexture = _path._made.Keep(OrderFx.SoftDot());
            _emberTexture = _path._made.Keep(OrderFx.Ember());
            _glintTexture = _path._made.Keep(OrderFx.Glint());
            _bubbleTexture = _path._made.Keep(OrderFx.Bubble());
            _raysTexture = _path._made.Keep(OrderFx.Rays(14));
            BuildFieldFx(root);
            BuildBatchFx(root);
            BuildResultFx(root);
            _path._ritual.InitRitual(root);

            if (course.Order.LoadProblem != null)
            {
                Debug.LogWarning("PathPresenter: the order: " + course.Order.LoadProblem);
            }
        }

        internal void UseOrderArt()
        {
            OrderCard card = _path._course.Order.Card;
            if (_orderOnScreens == card.OrderId)
            {
                return;
            }

            _orderOnScreens = card.OrderId;
            _visitor = VisitorArt(card.Visitor);
            _orderBrew = OrderPotionArt(card.Potion);
            Picture(_path._root.Q(UiNames.PotionOrderTobias), _visitor);
            Picture(_path._ritual._final, _orderBrew);
            for (int i = 0; i < PotionOrder.BatchCount; i++)
            {
                _essences[i] = EssenceArt(card.Brews[i].Essence);
                Picture(_path._root.Q(TrackIcons[i]), _essences[i]);
                Picture(_path._root.Q(BatchSlotIcons[i]), _essences[i]);
                Picture(_path._ritual._vials[i], _essences[i]);
            }

            _path._ritual.ApplyRitualTexts();
            _orderShown = null;
            _noticeShown = null;
        }

        internal void ShowVisitorMarks(bool visitor)
        {
            OrderCard card = visitor ? _path._course.Order.Card : null;
            bool ribbon = card != null && card.Visit != OrderVisit.Story;
            _path._card.EnableInClassList(RibbonedClass, ribbon);
            _path._root.Q(UiNames.PotionCardRibbonRow).EnableInClassList(ScreenHost.HiddenClass, !ribbon);
            if (ribbon)
            {
                _path._root.Q(UiNames.PotionCardRibbon).EnableInClassList(RibbonNewClass, card.Visit == OrderVisit.New);
                _path.SetLabel(UiNames.PotionCardRibbonText, card.Visit == OrderVisit.New ? _path._ui.Text.Get(TextKeys.OrderRibbonNew) : _path._ui.Text.Format(TextKeys.OrderRibbonPlace, card.Place));
            }

            Meeting? novelty = card != null ? _path._course.Coaching.NewIn(card) : null;
            _path._card.EnableInClassList(NovelClass, novelty != null);
            _path._root.Q(UiNames.PotionCardNovelty).EnableInClassList(ScreenHost.HiddenClass, novelty == null);
            if (novelty == null)
            {
                return;
            }

            bool fog = novelty == Meeting.Fog;
            _path.SetLabel(UiNames.PotionCardNoveltyText, _path._ui.Text.Get(fog ? TextKeys.OrderNoveltyFog : TextKeys.OrderNoveltySeal));
            VisualElement icon = _path._root.Q(UiNames.PotionCardNoveltyIcon);
            if (fog)
            {
                _fogIcon ??= _path._made.Keep(Shapes.Mist());
            }
            else
            {
                _sealIcon ??= _path._made.Keep(Shapes.WaxCap());
            }

            icon.style.backgroundImage = new StyleBackground(fog ? _fogIcon : _sealIcon);
            icon.style.unityBackgroundImageTintColor = fog ? new Color(0.9f, 0.87f, 1f) : new Color(0.86f, 0.22f, 0.2f);
        }

        internal Sprite VisitorArt(string visitor)
        {
            switch (visitor)
            {
                case TextKeys.VisitorWoodcutter:
                    return _path._content.Sprite(ArtKeys.VisitorWoodcutter);
                case TextKeys.VisitorMiller:
                    return _path._content.Sprite(ArtKeys.VisitorMiller);
                case TextKeys.VisitorRedcap:
                    return _path._content.Sprite(ArtKeys.VisitorRedcap);
                case TextKeys.VisitorFrog:
                    return _path._content.Sprite(ArtKeys.VisitorFrog);
                case TextKeys.VisitorBaker:
                    return _path._content.Sprite(ArtKeys.VisitorBaker);
                case TextKeys.VisitorHunter:
                    return _path._content.Sprite(ArtKeys.VisitorHunter);
                case TextKeys.VisitorStranger:
                    return _path._content.Sprite(ArtKeys.VisitorStranger);
                default:
                    return _path._content.Sprite(ArtKeys.VisitorShepherd);
            }
        }

        internal Sprite EssenceArt(int color)
        {
            switch (color)
            {
                case PuzzleState.Yellow:
                    return _path._content.Sprite(ArtKeys.EssenceBase);
                case PuzzleState.Orange:
                    return _path._content.Sprite(ArtKeys.EssenceSpark);
                case PuzzleState.Blue:
                    return _path._content.Sprite(ArtKeys.EssenceBinder);
                case PuzzleState.Red:
                    return _path._content.Sprite(ArtKeys.EssenceRed);
                case PuzzleState.Green:
                    return _path._content.Sprite(ArtKeys.EssenceGreen);
                default:
                    return _path._content.Sprite(ArtKeys.EssencePurple);
            }
        }

        internal Sprite OrderPotionArt(OrderPotion potion)
        {
            switch (potion)
            {
                case OrderPotion.Love:
                    return _path._content.Sprite(ArtKeys.PotionLove);
                case OrderPotion.Heal:
                    return _path._content.Sprite(ArtKeys.PotionHeal);
                case OrderPotion.Silver:
                    return _path._content.Sprite(ArtKeys.PotionSilver);
                default:
                    return _path._content.Sprite(ArtKeys.OrderBrew);
            }
        }

        private void BuildFieldFx(VisualElement root)
        {
            VisualElement back = root.Q(UiNames.PotionOrderFxBack);
            VisualElement front = root.Q(UiNames.PotionOrderFx);
            _doneRays = OrderFx.Glow(_raysTexture);
            back.Add(_doneRays);
            _doneGlow = OrderFx.Glow(_dotTexture);
            back.Add(_doneGlow);
            _doneCircle = Circle(back, 3, out _doneSlant);
            _doneEmbers = new Motes(_emberTexture, 31, 220);
            _doneGlints = new Motes(_glintTexture, 32, 40);
            front.Add(_doneEmbers);
            front.Add(_doneGlints);
            HideDoneFx();
        }

        private void BuildBatchFx(VisualElement root)
        {
            VisualElement back = root.Q(UiNames.PotionBatchFxBack);
            VisualElement front = root.Q(UiNames.PotionBatchFx);
            back.Add(ShadeLayer());
            _batchRays = OrderFx.Glow(_raysTexture);
            back.Add(_batchRays);
            _batchGlow = OrderFx.Glow(_dotTexture);
            back.Add(_batchGlow);
            _batchCircle = Circle(back, 4, out _batchSlant);
            _batchEmbers = new Motes(_emberTexture, 41, 240);
            _batchGlints = new Motes(_glintTexture, 42, 40);
            _batchSparks = new Motes(_emberTexture, 43, 160);
            front.Add(_batchEmbers);
            front.Add(_batchGlints);
            front.Add(_batchSparks);
        }

        private void BuildResultFx(VisualElement root)
        {
            VisualElement back = root.Q(UiNames.PotionResultFxBack);
            VisualElement front = root.Q(UiNames.PotionResultFx);
            back.Add(ShadeLayer());
            _resultFireflies = new Motes(_dotTexture, 61, 160);
            back.Add(_resultFireflies);
            _resultSparks = new Motes(_emberTexture, 62, 160);
            front.Add(_resultSparks);
            _resultGlow.style.backgroundImage = new StyleBackground(_dotTexture);
            _resultGlow.style.unityBackgroundImageTintColor = Candle;
        }

        internal static VisualElement ShadeLayer()
        {
            VisualElement shade = OrderFx.Layer("Order shade");
            shade.style.left = -ShadeBeyond;
            shade.style.right = -ShadeBeyond;
            shade.style.top = -ShadeBeyond;
            shade.style.bottom = -ShadeBeyond;
            shade.style.backgroundColor = Shade;
            return shade;
        }

        internal static Wreath Circle(VisualElement parent, int seed, out VisualElement slant)
        {
            slant = new VisualElement { name = "Rune slant", pickingMode = PickingMode.Ignore };
            slant.style.position = Position.Absolute;
            var circle = new Wreath(seed);
            OrderFx.Fill(circle);
            slant.Add(circle);
            parent.Add(slant);
            return circle;
        }

        internal static void PlaceCircle(VisualElement slant, Vector2 middle, float radius, float slantBy)
        {
            OrderFx.Center(slant, middle, radius * 2f, radius * 2f);
            slant.style.scale = new Scale(new Vector3(1f, slantBy, 1f));
        }

        internal static void Turn(VisualElement element, float degrees)
        {
            element.style.rotate = new Rotate(new Angle(degrees, AngleUnit.Degree));
        }

        internal static void Picture(VisualElement element, Sprite sprite)
        {
            if (element != null && sprite != null)
            {
                element.style.backgroundImage = new StyleBackground(sprite);
            }
        }

        internal void BindOrder(Palette palette)
        {
            _orderField.TargetPlate = _path._second.TargetPlate;
            _orderField.SelectedPlate = _path._second.SelectedPlate;
            _refusedPlate = _path.MakePlate("Refused plate", _path._made.Keep(Shapes.Plate(palette.GuidePlate, palette.GuideRefused, PathPresenter.SecondPlateRadius, PathPresenter.PlateRim, PathPresenter.PlateTexels)));

            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            for (int i = 0; i < OrderMixRows.Length && i < recipes.Count; i++)
            {
                int[] colors = new[] { recipes[i].First, recipes[i].Second, recipes[i].Result };
                for (int c = 0; c < colors.Length; c++)
                {
                    _path.PaintChip(_path._root.Q(OrderMixChips[i][c]), colors[c]);
                }
            }

            foreach (VisualElement hand in new[] { _orderField.Hand, _path._ritual._ritualHand })
            {
                hand.style.backgroundImage = new StyleBackground(_path._hand);
                if (_path._hand != null)
                {
                    float height = PathPresenter.HandHeight * PathPresenter.PointsPerUnit;
                    hand.style.height = height;
                    hand.style.width = height * _path._hand.rect.width / _path._hand.rect.height;
                    hand.style.transformOrigin = new TransformOrigin(Length.Percent(_path._handPivot.x * 100f), Length.Percent(_path._handPivot.y * 100f));
                }
            }

            _orderField.Words.EnableInClassList(ScreenHost.HiddenClass, _path._hand != null);
            _path._ritual.BindRitual(palette);
        }

        internal PathPresenter.Face OrderFace()
        {
            switch (_path._course.Order.Screen)
            {
                case OrderScreen.Request:
                    return PathPresenter.Face.OrderRequest;
                case OrderScreen.Field:
                    return PathPresenter.Face.OrderField;
                case OrderScreen.Restart:
                    return PathPresenter.Face.OrderRestart;
                case OrderScreen.BatchResult:
                    return Celebrating() ? PathPresenter.Face.OrderField : PathPresenter.Face.OrderBatch;
                case OrderScreen.Ritual:
                    return PathPresenter.Face.OrderRitual;
                case OrderScreen.Result:
                    return PathPresenter.Face.OrderResult;
                default:
                    return PathPresenter.Face.OrderLoad;
            }
        }

        private bool Celebrating()
        {
            PotionOrder order = _path._course.Order;
            return _path._face == PathPresenter.Face.OrderField && order.Screen == OrderScreen.BatchResult && order.Field != null && _donePlayed != order.Completed.Count && !order.SaveFailed;
        }

        public void LoseFocus()
        {
            if (_path._ritual._dragIndex >= 0 && _path._ritual._dragPointer >= 0)
            {
                _path._ritual.DropCarried();
            }
        }

        internal void HideOrderMarks()
        {
            if (_refusedPlate != null)
            {
                _refusedPlate.enabled = false;
            }
        }

        internal bool OrderBusy()
        {
            return _path._ritual._streaming >= 0 || _path._course.Order.RevealReady || _doneTime >= 0f;
        }

        internal void HidePause()
        {
            _pauseShown = false;
            _pause.AddToClassList(ScreenHost.HiddenClass);
        }

        internal bool OrderBack(out bool taken)
        {
            taken = false;
            switch (_path._face)
            {
                case PathPresenter.Face.OrderRestart:
                    _path._course.Order.CancelRestart();
                    taken = true;
                    return true;
                case PathPresenter.Face.OrderSave:
                    return true;
                case PathPresenter.Face.OrderField:
                case PathPresenter.Face.OrderRitual:
                    taken = true;
                    if (_pauseShown)
                    {
                        HidePause();
                        _path.Log("resume by the back key");
                        return true;
                    }

                    if (OrderBusy() || _path._ritual._dragIndex >= 0)
                    {
                        return true;
                    }

                    if (_path._ritual._picked >= 0)
                    {
                        _path._ritual.Unpick();
                        _path.Log("flask put back by the back key");
                        return true;
                    }

                    OrderPause();
                    return true;
                case PathPresenter.Face.OrderRequest:
                case PathPresenter.Face.OrderBatch:
                case PathPresenter.Face.OrderResult:
                case PathPresenter.Face.OrderLoad:
                    _path.Home();
                    taken = true;
                    return true;
                default:
                    return false;
            }
        }

        internal void OpenOrderMixes()
        {
            PotionOrder order = _path._course.Order;
            FreeField field = order.Field;
            if (field == null || field.Moving || order.SaveFailed || _pauseShown || !order.OnField)
            {
                return;
            }

            _path.ShowSheet(_orderSheet, _orderField);
            _path.Log("mixes open");
            _path._course.Facts?.MixesOpened(order.Card.OrderId, order.BatchIndex, false);
        }

        internal void OrderCardMain()
        {
            PotionOrder order = _path._course.Order;
            switch (_path._face)
            {
                case PathPresenter.Face.OrderRequest:
                    order.Accept();
                    _path.Log("order accepted");
                    break;
                case PathPresenter.Face.OrderRestart:
                    order.ConfirmRestart();
                    _path.Log("brew restarted");
                    break;
                case PathPresenter.Face.OrderLoad:
                    order.RestartAfterLoadFailure();
                    _path.Log("order restarted after the save that could not be read");
                    break;
                case PathPresenter.Face.OrderSave:
                {
                        bool saved = order.RetrySave();
                    _path.Log(saved ? "retry saved" : "retry failed: " + order.SaveProblem);
                    break;
                }
            }
        }

        internal void OrderCardSecond()
        {
            if (_path._face == PathPresenter.Face.OrderRestart)
            {
                _path._course.Order.CancelRestart();
                _path.Log("restart cancelled");
            }
        }

        internal bool OrderCardTexts(PathPresenter.Face face, out string title, out string text, out string main)
        {
            switch (face)
            {
                case PathPresenter.Face.OrderRequest:
                    title = _path._course.Order.Card.Title;
                    text = _path._course.Order.Card.Request;
                    main = TextKeys.OrderAccept;
                    return true;
                case PathPresenter.Face.OrderRestart:
                    title = TextKeys.OrderResetTitle;
                    text = TextKeys.OrderResetBody;
                    main = TextKeys.OrderRestart;
                    return true;
                case PathPresenter.Face.OrderLoad:
                    title = TextKeys.OrderLoadTitle;
                    text = TextKeys.OrderLoadBody;
                    main = TextKeys.OrderRestartOrder;
                    return true;
                case PathPresenter.Face.OrderSave:
                    title = TextKeys.PotionSaveTitle;
                    text = TextKeys.OrderSaveBody;
                    main = TextKeys.PotionSaveRetry;
                    return true;
                default:
                    title = null;
                    text = null;
                    main = null;
                    return false;
            }
        }

        internal void PrepareOrder(PathPresenter.Face face)
        {
            UseOrderArt();
            switch (face)
            {
                case PathPresenter.Face.OrderField:
                    _orderShown = null;
                    _noticeShown = null;
                    _hintPlayed = -1;
                    _hintVesselPlayed = -1;
                    _hintsOut = 0f;
                    break;
                case PathPresenter.Face.OrderBatch:
                    PrepareBatch();
                    break;
                case PathPresenter.Face.OrderRitual:
                    _path._ritual.PrepareRitual();
                    break;
                case PathPresenter.Face.OrderResult:
                    PrepareResult();
                    break;
            }
        }

        internal void LeaveOrderFace(PathPresenter.Face face)
        {
            if (_pauseShown)
            {
                HidePause();
            }

            if (_path._face == PathPresenter.Face.OrderField && face != PathPresenter.Face.OrderField)
            {
                _path.StopHand(_orderField);
                EndDone();
            }

            if (_path._face == PathPresenter.Face.OrderRitual && face != PathPresenter.Face.OrderRitual)
            {
                _path._ritual.DropOrderGesture();
            }
        }

        internal void TickOrder(PathPresenter.Face wanted, float dt)
        {
            if (_path._board == null || _path._palette == null)
            {
                return;
            }

            UseOrderArt();
            PotionOrder order = _path._course.Order;
            bool onField = (_path._face == PathPresenter.Face.OrderField || wanted == PathPresenter.Face.OrderField) && order.Field != null;
            if (onField)
            {
                FreeField field = order.Field;
                _path.Relay(_orderField, field, field.Puzzle.State, field.Revision, order.PourShown);
                ShowOrderField(field, dt);
            }
            else if (_refusedPlate != null)
            {
                _refusedPlate.enabled = false;
            }

            TickDone(dt);
            if (_path._face == PathPresenter.Face.OrderBatch)
            {
                TickBatch(dt);
            }

            if (_path._face == PathPresenter.Face.OrderRitual)
            {
                _path._ritual.TickRitual(dt);
            }

            if (_path._face == PathPresenter.Face.OrderResult)
            {
                TickResult(dt);
            }
        }

        private void ShowOrderField(FreeField field, float dt)
        {
            PotionOrder order = _path._course.Order;
            PuzzleState state = field.Puzzle.State;
            int goal = field.Goal;
            int filled = goal >= 0 ? state.Size(goal) : 0;
            Localization text = _path._ui.Text;
            string key = string.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2}/{3}", order.BatchIndex, filled, order.Completed.Count, order.HintsLeft);
            if (key != _orderShown)
            {
                _orderShown = key;
                string heading = text.Get(order.Card.Heading);
                _path.SetLabel(UiNames.PotionOrderHeading, heading);
                _path._root.Q(UiNames.PotionOrderHeading).EnableInClassList(LongTitleClass, heading.Length > LongTitle);
                _path.SetLabel(UiNames.PotionOrderStage, text.Format(TextKeys.OrderStage, order.BatchIndex + 1, PotionOrder.BatchCount));
                _path.SetLabel(UiNames.PotionOrderGoal, text.Get(order.Card.Brews[order.BatchIndex].Name));
                _path.SetLabel(UiNames.PotionOrderGoalRule, text.Get(TextKeys.OrderRecipeRule));
                ShowTrack(_trackSlots, order.Completed.Count, order.BatchIndex);
                int capacity = goal >= 0 ? state.Capacity(goal) : 0;
                var about = new StringBuilder();
                for (int i = 0; i < _goalChips.Length; i++)
                {
                    VisualElement chip = _goalChips[i];
                    bool shown = i < capacity;
                    chip.EnableInClassList(ScreenHost.HiddenClass, !shown);
                    if (!shown)
                    {
                        continue;
                    }

                    int color = state.RecipeAt(goal, i);
                    _path.PaintChip(chip, color);
                    chip.EnableInClassList(NextChipClass, i == filled);
                    chip.EnableInClassList(InChipClass, i < filled);
                    about.Append(i > 0 ? ", " : string.Empty).Append(text.Get(PathPresenter.ColorNames[color % PathPresenter.ColorNames.Length]));
                }

                _path._root.Q(className: "potion-order-recipe").tooltip = about.ToString();
                _hintCount.text = order.HintsLeft.ToString(CultureInfo.InvariantCulture);
                _orderHint.EnableInClassList(SpentClass, order.HintsLeft <= 0);
                _orderHint.tooltip = text.Format(TextKeys.OrderHintsLeft, order.HintsLeft);

                _orderMixes.RemoveFromClassList(ScreenHost.HiddenClass);
            }

            bool busy = _path._board != null && _path._board.Busy;
            bool shownNow = _path._face == PathPresenter.Face.OrderField && !_path._changing;

            if (_fieldPourWaits && _fieldPourOwner == field && !order.SaveFailed && shownNow && !busy && _path._layout != null && _path._boardOwner == field)
            {
                _fieldPourWaits = false;
                _path._audio.Play(Sounds.Pour);
                _path._board.Pour(_fieldPour, field.Puzzle.State);
                busy = true;
                _path.Log("the pour is drawn after its save");
            }

            if (_splashWaiting && !busy && !field.Moving)
            {
                _splashWaiting = false;
                Splash();
            }

            bool still = shownNow && !busy && order.Still;
            if (shownNow)
            {
                _path._coachWanted = true;
                _path.PulseNext(_goalChips, _path._game.Preferences.ShortMotion);
            }

            _orderUndo.SetEnabled(order.CanUndo && !busy);
            _orderHint.SetEnabled(order.CanHint && !busy);
            _orderMixes.SetEnabled(order.Still && !busy);
            _orderPause.SetEnabled(order.OnField && !busy && !order.SaveFailed);

            if (_hintsOut > 0f)
            {
                _hintsOut -= dt;
            }

            if (still)
            {
                field.Think(DeadEndPositions);
            }

            FieldForecast forecast = still && !_path._mixesShown ? field.Forecast() : default;
            int refused = -1;
            string notice;
            if (!order.OnField)
            {
                notice = string.Empty;
            }
            else if (_hintsOut > 0f)
            {
                notice = "hints out";
            }
            else if (still && field.Notice == FieldNotice.Refused)
            {
                refused = field.RefusedVessel;
                notice = "refused " + refused.ToString(CultureInfo.InvariantCulture);
            }
            else if (still && field.DeadEnd && !(_path._coach.SpotlightUp && _path._spotField == null))
            {
                notice = DeadEndNotice;
            }
            else if (forecast.Kind == ForecastKind.Mix)
            {
                notice = string.Format(CultureInfo.InvariantCulture, "mix {0}+{1}={2}x{3}", forecast.Recipe.First, forecast.Recipe.Second, forecast.Recipe.Result, forecast.Portions);
            }
            else if (forecast.Kind == ForecastKind.Pour)
            {
                notice = string.Format(CultureInfo.InvariantCulture, "pour {0}x{1}", forecast.Color, forecast.Portions);
            }
            else if (forecast.Kind == ForecastKind.Refused)
            {
                refused = forecast.Target;
                notice = "cauldron refuses " + forecast.Color.ToString(CultureInfo.InvariantCulture);
            }
            else if (still && field.Notice == FieldNotice.Hint)
            {
                notice = "hint";
            }
            else if (still && field.Notice == FieldNotice.NoHint)
            {
                notice = "no hint";
            }
            else
            {
                notice = string.Empty;
            }

            if (notice != _noticeShown)
            {
                _noticeShown = notice;
                ShowNotice(field, forecast, notice);
            }

            bool laid = shownNow && _path._layout != null && _path._boardOwner == field;
            int selected = still ? field.Puzzle.Selected : -1;
            int hint = still && field.HintShown ? field.HintVessel : -1;
            _path.Plate(_path._selectedPlate, selected, _orderField, laid);
            _path.Plate(_path._targetPlate, hint == selected ? -1 : hint, _orderField, laid);
            if (_path._targetPlate != null && _path._targetPlate.enabled)
            {
                _path._targetPlate.color = new Color(1f, 1f, 1f, 0.4f + 0.6f * _path._coach.Pulse(_path._game.Preferences.ShortMotion));
            }
            _path.Plate(_refusedPlate, refused == selected ? -1 : refused, _orderField, laid);

            if (_path._hand != null && laid && still && hint >= 0 && !_path._mixesShown && !_pauseShown)
            {
                if (field.HintCount != _hintPlayed || hint != _hintVesselPlayed)
                {
                    _hintPlayed = field.HintCount;
                    _hintVesselPlayed = hint;
                    _hintHandGone = 0f;
                    _path.StartGesture(_orderField, hint, false);
                    _path.Log("hand on " + hint.ToString(CultureInfo.InvariantCulture));
                }
                else if (_path._gesture < 0f)
                {
                    _hintHandGone += dt;
                    if (_hintHandGone >= HintHandPause)
                    {
                        _hintHandGone = 0f;
                        _path.StartGesture(_orderField, hint, false);
                    }
                }

                _path.DrawGesture(_orderField, dt);
            }
            else
            {
                if (hint < 0)
                {
                    _hintVesselPlayed = -1;
                }

                _path.StopHand(_orderField);
            }

            CoachOrder(field, order, still, laid);
        }

        private void CoachOrder(FreeField field, PotionOrder order, bool still, bool laid)
        {
            Coaching coaching = _path._course.Coaching;
            if (_coachDismissed)
            {
                coaching.PutAway();
            }

            string key = string.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2}/{3}", order.Card.OrderId, order.BatchIndex, field.Revision, field.Moves);
            if (_path._coach.SpotlightUp && _path._spotField == null && (!still || key != _orderSpotKey || _path._mixesShown))
            {
                _path._coach.HideSpotlight();
            }

            _path._glowTargets.Clear();
            if (still && field.DeadEnd && !_path._mixesShown)
            {
                _path._glowTargets.Add(ButtonRect(_orderUndo));
            }

            if (laid && still && !_path._mixesShown && !_pauseShown && !_path._coach.SpotlightUp && !_path._shopView.Covers)
            {
                string brew = order.Card.OrderId + "/" + order.BatchIndex.ToString(CultureInfo.InvariantCulture);
                CoachTip tip = coaching.ForOrder(brew, order.HintsLeft, field);
                switch (tip.Kind)
                {
                    case CoachTipKind.DeadEnd:
                        SpotOrder(key, new[] { ButtonRect(_orderUndo) }, TextKeys.CoachDeadEnd, ButtonTip(_orderUndo), null, true, PathPresenter.ButtonHandHeight * PathPresenter.PointsPerUnit);
                        break;
                    case CoachTipKind.Hints:
                        SpotOrder(key, new[] { ButtonRect(_orderHint) }, TextKeys.CoachHints, Vector2.zero, null, false, 0f);
                        break;
                    case CoachTipKind.UnneededMix:
                        Move move = tip.Move;
                        float height = (_path.IsCauldron(move.From) ? PathPresenter.CauldronHandHeight : PathPresenter.HandHeight) * PathPresenter.PointsPerUnit;
                        SpotOrder(key, new[] { _path.VesselRect(move.From), _path.VesselRect(move.To) }, TextKeys.CoachUnneededMix, _path.VesselTip(move.From) * PathPresenter.PointsPerUnit, _path.VesselTip(move.To) * PathPresenter.PointsPerUnit, true, height);
                        break;
                    case CoachTipKind.TwoMixes:
                        SpotOrder(key, new[] { ChipsRect(_goalChips) }, TextKeys.CoachTwoMixes, Vector2.zero, null, false, 0f);
                        break;
                    case CoachTipKind.RecipeChecks:
                        SpotOrder(key, new[] { ChipsRect(_goalChips) }, TextKeys.CoachRecipeChecks, Vector2.zero, null, false, 0f);
                        break;
                    case CoachTipKind.Fog:
                        int fogged = tip.Move.From;
                        SpotOrder(key, new[] { _path.VesselRect(fogged) }, TextKeys.CoachFog, _path.VesselTip(fogged) * PathPresenter.PointsPerUnit, null, false, PathPresenter.HandHeight * PathPresenter.PointsPerUnit);
                        break;
                    case CoachTipKind.Seal:
                        int sealedFlask = tip.Move.From;
                        SpotOrder(key, new[] { _path.VesselRect(sealedFlask) }, TextKeys.CoachSeal, _path.VesselTip(sealedFlask) * PathPresenter.PointsPerUnit, null, false, PathPresenter.HandHeight * PathPresenter.PointsPerUnit);
                        break;
                }
            }

            if (!_path._coach.SpotlightUp)
            {
                _path._coach.Glow(_path._glowTargets);
            }
        }

        private void SpotOrder(string key, IReadOnlyList<Rect> holes, string words, Vector2 from, Vector2? to, bool passThrough, float handHeight)
        {
            _orderSpotKey = key;
            _path._spotField = null;
            _path._coach.Spotlight(holes, _path._ui.Text.Get(words), from, to, handHeight, passThrough);
            _path.Log("spotlight " + words);
        }

        private Rect ButtonRect(VisualElement button)
        {
            return button.ChangeCoordinatesTo(_path._coachBoard, new Rect(Vector2.zero, button.layout.size));
        }

        private Vector2 ButtonTip(VisualElement button)
        {
            Vector2 size = button.layout.size;
            return button.ChangeCoordinatesTo(_path._coachBoard, new Vector2(size.x / 2f, size.y * PathPresenter.ButtonTipDown));
        }

        internal Rect ChipsRect(VisualElement[] chips)
        {
            Rect box = Rect.zero;
            bool any = false;
            foreach (VisualElement chip in chips)
            {
                if (chip.ClassListContains(ScreenHost.HiddenClass))
                {
                    continue;
                }

                Rect r = chip.ChangeCoordinatesTo(_path._coachBoard, new Rect(Vector2.zero, chip.layout.size));
                box = any ? Rect.MinMaxRect(Mathf.Min(box.xMin, r.xMin), Mathf.Min(box.yMin, r.yMin), Mathf.Max(box.xMax, r.xMax), Mathf.Max(box.yMax, r.yMax)) : r;
                any = true;
            }

            return box;
        }

        internal void ShowTrack(VisualElement[] slots, int done, int now)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                VisualElement slot = slots[i];
                slot.EnableInClassList(TrackDoneClass, i < done);
                slot.EnableInClassList(TrackNowClass, i == now && i >= done);
                Label number = slot.Q<Label>(className: "ov-track-number");
                if (number != null)
                {
                    number.text = (i + 1).ToString(CultureInfo.InvariantCulture);
                }

                slot.tooltip = _path._ui.Text.Get(_path._course.Order.Card.Brews[i].Name);
            }
        }

        private void ShowNotice(FreeField field, FieldForecast forecast, string notice)
        {
            Localization text = _path._ui.Text;
            _orderNotice.EnableInClassList(ScreenHost.HiddenClass, notice.Length == 0);
            if (notice.Length == 0)
            {
                return;
            }

            if (notice == DeadEndNotice)
            {
                _forecastLine.AddToClassList(ScreenHost.HiddenClass);
                _path.SetLabel(UiNames.PotionOrderNoticeWords, text.Get(TextKeys.CoachDeadEnd));
                _orderNotice.tooltip = string.Empty;
                _path.Log("notice " + notice);
                return;
            }

            bool refused = field.Notice == FieldNotice.Refused || forecast.Kind == ForecastKind.Refused;
            bool line = !refused && (forecast.Kind == ForecastKind.Mix || forecast.Kind == ForecastKind.Pour) && _hintsOut <= 0f;
            _forecastLine.EnableInClassList(ScreenHost.HiddenClass, !line);
            string words;
            if (_hintsOut > 0f)
            {
                words = TextKeys.OrderHintsOut;
            }
            else if (refused)
            {
                words = TextKeys.OrderRefused;
            }
            else if (line)
            {
                words = TextKeys.CauldronPreview;
            }
            else
            {
                words = field.Notice == FieldNotice.Hint ? TextKeys.OrderSeekHint : TextKeys.OrderNoHint;
            }

            _path.SetLabel(UiNames.PotionOrderNoticeWords, text.Get(words));
            if (line)
            {
                bool mix = forecast.Kind == ForecastKind.Mix;
                _path.PaintChip(_path._root.Q(UiNames.PotionOrderForecastA), mix ? forecast.Recipe.First : forecast.Color);
                if (mix)
                {
                    _path.PaintChip(_path._root.Q(UiNames.PotionOrderForecastB), forecast.Recipe.Second);
                    _path.PaintChip(_path._root.Q(UiNames.PotionOrderForecastC), forecast.Recipe.Result);
                }

                foreach (string name in new[] { UiNames.PotionOrderForecastPlus, UiNames.PotionOrderForecastB, UiNames.PotionOrderForecastArrow, UiNames.PotionOrderForecastC })
                {
                    _path._root.Q(name).EnableInClassList(ScreenHost.HiddenClass, !mix);
                }

                _path.SetLabel(UiNames.PotionOrderForecastAmount, text.Format(TextKeys.CauldronPreviewAmount, forecast.Portions));
                _orderNotice.tooltip = mix ? _path.RowAbout(RecipeRowOf(forecast.Recipe)) : string.Empty;
            }
            else
            {
                _orderNotice.tooltip = string.Empty;
            }

            _path.Log("notice " + notice);
        }

        private static int RecipeRowOf(MixRecipe recipe)
        {
            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].Result == recipe.Result)
                {
                    return i;
                }
            }

            return 0;
        }

        internal void PressOrder(Vector2 world)
        {
            PotionOrder order = _path._course.Order;
            FreeField field = order.Field;
            if (field == null || _path._changing || _path._mixesShown || _pauseShown || _path._board == null || _path._board.Busy || _path._layout == null || _path._boardOwner != field || !order.OnField || order.SaveFailed)
            {
                return;
            }

            _hintsOut = 0f;
            int bottle = _path._board.BottleAt(world);
            TapOutcome tap = order.Tap(bottle);
            switch (tap.Kind)
            {
                case TapKind.Selected:
                case TapKind.Reselected:
                    _path._audio.Play(Sounds.Lift);
                    break;
                case TapKind.Poured when order.SaveFailed:
                    _fieldPourWaits = true;
                    _fieldPour = tap.Pour;
                    _fieldPourOwner = field;
                    break;
                case TapKind.Poured:
                    _path._audio.Play(Sounds.Pour);
                    _path._board.Pour(tap.Pour, field.Puzzle.State);
                    _splashWaiting = true;
                    _splashTo = tap.Pour.To;
                    _splashColor = tap.Pour.MixedColor >= 0 ? tap.Pour.MixedColor : tap.Pour.Color;
                    _splashFilled = tap.Pour.Completed;
                    break;
                case TapKind.Refused:
                    if (field.Notice == FieldNotice.Refused)
                    {
                        _path._audio.Play(Sounds.Nope);
                        _path._board.Shake(bottle);
                    }

                    break;
            }

            if (tap.Kind != TapKind.Ignored)
            {
                string detail = tap.Kind == TapKind.Poured ? " " + tap.Pour.Quantity.ToString(CultureInfo.InvariantCulture) : tap.Kind == TapKind.Refused || tap.Kind == TapKind.Reselected ? " " + tap.Refusal : string.Empty;
                _path.Log("tap " + bottle.ToString(CultureInfo.InvariantCulture) + " " + tap.Kind + detail);
            }

            if (order.SaveFailed)
            {
                Debug.LogWarning("PathPresenter: the order's save failed: " + order.SaveProblem);
            }
        }

        private void Splash()
        {
            if (_path._game.Preferences.ShortMotion || _path._layout == null || _splashTo < 0 || _splashTo >= _path._layout.Vessels.Count || _path._palette == null)
            {
                return;
            }

            BoxU box = _path._layout.Vessels[_splashTo];
            var at = new Vector2((box.X + box.Width / 2f) * PathPresenter.PointsPerUnit, (box.Y + box.Height * 0.3f) * PathPresenter.PointsPerUnit);
            var color = Color.Lerp(_path._palette.LiquidOf(_splashColor), Color.white, 0.25f);
            _doneEmbers.Burst(at, 22, 140f, 380f, 0.35f, 0.75f, 12f, 26f, color, 2.2f, -560f, -90f, 150f);
            _doneGlints.Burst(at, _splashFilled ? 7 : 2, 60f, 240f, 0.35f, 0.7f, 50f, 96f, Color.white, 2.5f);
            if (_splashFilled)
            {
                _doneEmbers.Burst(at, 26, 160f, 460f, 0.5f, 1f, 12f, 28f, Gold, 2f, 120f);
            }
        }

        private bool FieldTakes()
        {
            return _path.Ready() && _path._face == PathPresenter.Face.OrderField && !_path._mixesShown && !_pauseShown && (_path._board == null || !_path._board.Busy);
        }

        private void TickDone(float dt)
        {
            if (!Celebrating())
            {
                if (_doneTime >= 0f)
                {
                    EndDone();
                }

                _doneEmbers.Tick(dt);
                _doneGlints.Tick(dt);
                return;
            }

            if (_doneTime < 0f)
            {
                StartDone();
            }
            else
            {
                _doneTime += dt;
            }

            bool shortMotion = _path._game.Preferences.ShortMotion;
            float t = _doneTime;
            float banner = shortMotion ? 1f : Mathf.Clamp01((t - DoneBannerAt) / 0.35f);
            _done.style.opacity = shortMotion ? 1f : Mathf.Clamp01((t - DoneBannerAt) / 0.18f);
            _doneCard.style.scale = new Scale(Vector3.one * Mathf.LerpUnclamped(0.72f, 1f, shortMotion ? 1f : OrderFx.Pop(banner)));
            float seal = shortMotion ? 1f : Mathf.Clamp01((t - DoneSealAt) / 0.22f);
            _doneSeal.style.opacity = seal;
            _doneSeal.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.9f, 1f, seal * seal));
            if (!_doneStamped && (shortMotion || t >= DoneSealAt + 0.2f))
            {
                _doneStamped = true;
                _path._audio.Play(Sounds.Cork);
                if (!shortMotion)
                {
                    Vector2 at = _doneSeal.ChangeCoordinatesTo(_orderField.Board, _doneSeal.contentRect.center);
                    _doneGlints.Burst(at, 10, 120f, 380f, 0.4f, 0.8f, 34f, 70f, Gold, 3f);
                }
            }

            float breath = 0.75f + 0.25f * Mathf.Sin(t * 5f);
            _doneGlow.style.opacity = Mathf.Clamp01(t / 0.3f) * 0.8f * breath;
            _doneRays.style.opacity = Mathf.Clamp01(t / 0.4f) * 0.6f;
            Turn(_doneRays, t * 18f);
            _doneCircle.style.opacity = Mathf.Clamp01(t / 0.4f);
            Turn(_doneCircle, t * 14f);
            if (!shortMotion)
            {
                if (_doneEmbers.Next(0f, 1f) < dt * 42f)
                {
                    Vector2 from = _doneAt + new Vector2(_doneEmbers.Next(-120f, 120f), _doneEmbers.Next(40f, 170f));
                    _doneEmbers.Emit(from, new Vector2(_doneEmbers.Next(-30f, 30f), _doneEmbers.Next(-280f, -130f)), _doneEmbers.Next(1f, 1.9f), _doneEmbers.Next(16f, 36f), Ember, 0.3f, 0f, 14f, true);
                }

                if (_doneGlints.Next(0f, 1f) < dt * 8f)
                {
                    Vector2 at = _doneAt + new Vector2(_doneGlints.Next(-90f, 90f), _doneGlints.Next(-140f, 100f));
                    _doneGlints.Emit(at, Vector2.zero, _doneGlints.Next(0.4f, 0.75f), _doneGlints.Next(50f, 100f), Color.white);
                }
            }

            _doneEmbers.Tick(dt);
            _doneGlints.Tick(dt);
            if (t >= (shortMotion ? ShortDoneTime : DoneTime))
            {
                _donePlayed = _path._course.Order.Completed.Count;
                EndDone();
                _path.Log("the brew done is shown on its field");
            }
        }

        private void StartDone()
        {
            PotionOrder order = _path._course.Order;
            FreeField field = order.Field;
            _doneTime = 0f;
            _doneStamped = false;
            int index = Mathf.Clamp(order.BatchIndex, 0, PotionOrder.BatchCount - 1);
            _path.SetLabel(UiNames.PotionOrderDoneWords, _path._ui.Text.Get(_path._course.Order.Card.Brews[index].Done));
            _done.RemoveFromClassList(ScreenHost.HiddenClass);
            _done.style.opacity = 0f;
            _doneSeal.style.opacity = 0f;
            _orderNotice.AddToClassList(ScreenHost.HiddenClass);
            _noticeShown = null;
            _path.StopHand(_orderField);
            int goal = field.Goal;
            if (_path._layout != null && goal >= 0 && goal < _path._layout.Vessels.Count)
            {
                BoxU box = _path._layout.Vessels[goal];
                _doneAt = new Vector2((box.X + box.Width / 2f) * PathPresenter.PointsPerUnit, (box.Y + box.Height / 2f) * PathPresenter.PointsPerUnit);
                float size = Mathf.Max(box.Width, box.Height) * PathPresenter.PointsPerUnit;
                OrderFx.Center(_doneGlow, _doneAt, size * 2.4f, size * 2.4f);
                _doneGlow.style.unityBackgroundImageTintColor = Candle;
                OrderFx.Center(_doneRays, _doneAt, size * 2.6f, size * 2.6f);
                _doneRays.style.unityBackgroundImageTintColor = Gold;
                PlaceCircle(_doneSlant, new Vector2(_doneAt.x, (box.Y + box.Height) * PathPresenter.PointsPerUnit), Mathf.Max(150f, box.Width * PathPresenter.PointsPerUnit), 0.34f);
            }
            else
            {
                _doneAt = new Vector2(540f, 1200f);
            }

            _doneGlow.RemoveFromClassList(ScreenHost.HiddenClass);
            _doneRays.RemoveFromClassList(ScreenHost.HiddenClass);
            _doneRays.style.opacity = 0f;
            _doneSlant.RemoveFromClassList(ScreenHost.HiddenClass);
            _doneCircle.Color = RuneAmber;
            _path._audio.Play(Sounds.Helper);
            if (!_path._game.Preferences.ShortMotion)
            {
                _doneEmbers.Burst(_doneAt, 60, 180f, 600f, 0.6f, 1.4f, 14f, 36f, Ember, 2.2f, 60f);
                var essence = Color.Lerp(_path._palette.LiquidOf(_path._course.Order.Card.Brews[index].Essence), Color.white, 0.2f);
                _doneEmbers.Burst(_doneAt, 40, 220f, 640f, 0.5f, 1.1f, 14f, 32f, essence, 2.4f, 40f);
                _doneGlints.Burst(_doneAt, 8, 120f, 420f, 0.4f, 0.8f, 60f, 110f, Color.white, 2.5f);
                VisualElement slot = _trackSlots[index];
                Vector2 at = slot.ChangeCoordinatesTo(_orderField.Board, slot.contentRect.center);
                _doneGlints.Burst(at, 8, 80f, 260f, 0.4f, 0.8f, 30f, 60f, Gold, 3f);
            }

            ShowTrack(_trackSlots, order.Completed.Count, -1);
            _path.Log("the brew done shows on its field");
        }

        private void EndDone()
        {
            _doneTime = -1f;
            _done.AddToClassList(ScreenHost.HiddenClass);
            HideDoneFx();
            _orderShown = null;
        }

        private void HideDoneFx()
        {
            _doneGlow.AddToClassList(ScreenHost.HiddenClass);
            _doneRays.AddToClassList(ScreenHost.HiddenClass);
            _doneSlant.AddToClassList(ScreenHost.HiddenClass);
            _doneEmbers.Clear();
            _doneGlints.Clear();
        }

        private void PrepareBatch()
        {
            PotionOrder order = _path._course.Order;
            int index = Mathf.Clamp(order.BatchIndex, 0, PotionOrder.BatchCount - 1);
            Localization text = _path._ui.Text;
            _path.SetLabel(UiNames.PotionBatchTitle, text.Get(_path._course.Order.Card.Brews[index].Done));
            _path.SetLabel(UiNames.PotionBatchStage, text.Format(TextKeys.OrderStageDone, index + 1, PotionOrder.BatchCount));
            _path.SetLabel(UiNames.PotionBatchCount, text.Format(TextKeys.OrderFlasks, order.Completed.Count, PotionOrder.BatchCount));
            _path.SetLabel(UiNames.PotionBatchMainLabel, text.Get(index < PotionOrder.BatchCount - 1 ? TextKeys.OrderNext : TextKeys.OrderToBowl));
            _path.SetLabel(UiNames.PotionBatchHomeLabel, text.Get(TextKeys.EntryBack));
            Picture(_batchVial, _essences[index]);
            _batchVial.tooltip = text.Get(_path._course.Order.Card.Brews[index].Name);
            ShowTrack(_batchSlots, order.Completed.Count, -1);
            _batchStars = index < order.Stars.Count ? order.Stars[index] : 0;
            int hints = order.HintsHere;
            string note;
            if (_batchStars <= 0)
            {
                note = string.Empty;
            }
            else if (hints == 1)
            {
                note = text.Get(TextKeys.OrderNoteHint);
            }
            else if (hints > 1)
            {
                note = text.Format(TextKeys.OrderNoteHints, hints);
            }
            else
            {
                note = text.Get(_batchStars >= PotionOrder.MaxStars ? TextKeys.OrderNotePerfect : TextKeys.OrderNoteMoves);
            }

            _path.SetLabel(UiNames.PotionBatchNote, note);
            _path._root.Q(UiNames.PotionBatchNote).EnableInClassList(ScreenHost.HiddenClass, note.Length == 0);
            _batchLit = 0;
            for (int i = 0; i < _batchMedals.Length; i++)
            {
                _batchMedals[i].RemoveFromClassList(MedalOnClass);
                _batchMedals[i].style.scale = new Scale(Vector3.one);
                _batchMedals[i].parent.EnableInClassList(ScreenHost.HiddenClass, _batchStars <= 0);
            }

            _batchTime = 0f;
            _batchEmbers.Clear();
            _batchGlints.Clear();
            _batchSparks.Clear();
            _batchVial.style.opacity = 0f;
        }

        private void TickBatch(float dt)
        {
            _batchTime += dt;
            bool shortMotion = _path._game.Preferences.ShortMotion;
            float t = _batchTime;
            float rise = shortMotion ? 1f : OrderFx.EaseOut(t / BatchRise);
            _batchVial.style.opacity = rise;
            _batchVial.style.translate = new Translate(0f, (1f - rise) * 90f);
            _batchVial.style.scale = new Scale(Vector3.one * Mathf.Lerp(0.86f, 1f, rise));

            Rect box = _batchVial.layout;
            if (!float.IsNaN(box.width) && box.width > 1f)
            {
                Vector2 middle = box.center;
                float breath = 0.8f + 0.2f * Mathf.Sin(t * 3.2f);
                OrderFx.Center(_batchGlow, middle, box.width * 1.9f, box.width * 1.9f);
                _batchGlow.style.unityBackgroundImageTintColor = Candle;
                _batchGlow.style.opacity = 0.6f * breath * Mathf.Clamp01(t / 0.4f);
                OrderFx.Center(_batchRays, middle, box.width * 2.1f, box.width * 2.1f);
                _batchRays.style.unityBackgroundImageTintColor = Gold;
                _batchRays.style.opacity = 0.55f * Mathf.Clamp01(t / 0.6f);
                Turn(_batchRays, t * 12f);
                PlaceCircle(_batchSlant, new Vector2(middle.x, box.yMax - box.height * 0.06f), box.width * 0.72f, 0.32f);
                _batchCircle.Color = RuneAmber;
                _batchCircle.style.opacity = Mathf.Clamp01(t / 0.5f);
                Turn(_batchCircle, t * 10f);
                if (!shortMotion)
                {
                    if (_batchEmbers.Next(0f, 1f) < dt * 34f)
                    {
                        var from = new Vector2(middle.x + _batchEmbers.Next(-box.width * 0.4f, box.width * 0.4f), box.yMax - _batchEmbers.Next(0f, box.height * 0.2f));
                        _batchEmbers.Emit(from, new Vector2(_batchEmbers.Next(-25f, 25f), _batchEmbers.Next(-230f, -110f)), _batchEmbers.Next(1.2f, 2.2f), _batchEmbers.Next(12f, 28f), Ember, 0.25f, 0f, 16f, true);
                    }

                    if (_batchGlints.Next(0f, 1f) < dt * 3f)
                    {
                        var at = new Vector2(middle.x + _batchGlints.Next(-box.width * 0.3f, box.width * 0.3f), middle.y + _batchGlints.Next(-box.height * 0.35f, box.height * 0.3f));
                        _batchGlints.Emit(at, Vector2.zero, _batchGlints.Next(0.45f, 0.8f), _batchGlints.Next(46f, 90f), Color.white);
                    }
                }
            }

            for (int i = 0; i < _batchMedals.Length; i++)
            {
                float at = shortMotion ? 0f : StarsFrom + StarEvery * i;
                VisualElement medal = _batchMedals[i];
                if (i < _batchStars && t >= at)
                {
                    if (_batchLit <= i)
                    {
                        _batchLit = i + 1;
                        medal.AddToClassList(MedalOnClass);
                        _path._audio.Play(Sounds.Helper);
                        if (!shortMotion)
                        {
                            Vector2 middle = medal.ChangeCoordinatesTo(_batchBoard, medal.contentRect.center);
                            _batchSparks.Burst(middle, 44, 200f, 620f, 0.5f, 1.1f, 12f, 30f, Gold, 2.6f, 120f);
                            _batchGlints.Emit(middle, Vector2.zero, 0.35f, 260f, Color.white);
                            _batchGlints.Burst(middle, 5, 160f, 420f, 0.35f, 0.7f, 50f, 90f, Color.white, 2.5f);
                        }
                    }

                    float pop = shortMotion ? 1f : Mathf.Clamp01((t - at) / 0.32f);
                    medal.style.scale = new Scale(Vector3.one * Mathf.LerpUnclamped(1.45f, 1f, OrderFx.Pop(pop)));
                }
            }

            _batchEmbers.Tick(dt);
            _batchGlints.Tick(dt);
            _batchSparks.Tick(dt);
        }

        private void PrepareResult()
        {
            PotionOrder order = _path._course.Order;
            Localization text = _path._ui.Text;
            _path.SetLabel(UiNames.PotionResultTitle, text.Get(TextKeys.OrderComplete));
            _path.SetLabel(UiNames.PotionResultText, text.Get(order.Card.Thanks));
            Picture(_path._root.Q(UiNames.PotionResultTobias), _visitor);
            for (int i = 0; i < PotionOrder.BatchCount; i++)
            {
                Picture(_path._root.Q(ResultSlotIcons[i]), _essences[i]);
            }

            _path.SetLabel(UiNames.PotionResultNextLabel, text.Get(TextKeys.OrderNextOrder));
            _path.SetLabel(UiNames.PotionResultMainLabel, text.Get(TextKeys.EntryBack));
            _path.SetLabel(UiNames.PotionResultAgainLabel, text.Get(TextKeys.PotionAgain));
            bool rated = order.OrderStars > 0;
            _resultStarsRow.EnableInClassList(ScreenHost.HiddenClass, !rated);
            VisualElement total = _path._root.Q(UiNames.PotionResultTotal);
            total.EnableInClassList(ScreenHost.HiddenClass, !rated);
            _path.SetLabel(UiNames.PotionResultTotal, text.Format(TextKeys.OrderStarsTotal, order.TotalStars, PotionOrder.BatchCount * PotionOrder.MaxStars));
            ShowTrack(_resultSlots, PotionOrder.BatchCount, -1);
            _resultStars = order.OrderStars;
            _resultLit = 0;
            foreach (VisualElement medal in _resultMedals)
            {
                medal.RemoveFromClassList(MedalOnClass);
                medal.style.scale = new Scale(Vector3.one);
            }

            _resultTime = 0f;
            _resultStamped = false;
            _resultSeal.style.opacity = 0f;
            _resultFireflies.Clear();
            _resultSparks.Clear();
        }

        private void TickResult(float dt)
        {
            _resultTime += dt;
            bool shortMotion = _path._game.Preferences.ShortMotion;
            float t = _resultTime;
            Rect board = _resultBoard.layout;

            if (!shortMotion && !float.IsNaN(board.width) && _resultFireflies.Next(0f, 1f) < dt * 11f)
            {
                var from = new Vector2(_resultFireflies.Next(40f, 1040f), _resultFireflies.Next(board.height * 0.15f, board.height * 0.98f));
                _resultFireflies.Emit(from, new Vector2(_resultFireflies.Next(-24f, 24f), _resultFireflies.Next(-46f, -12f)), _resultFireflies.Next(2.6f, 4.6f), _resultFireflies.Next(16f, 34f), Firefly, 0f, 0f, 22f, true);
            }

            _resultGlow.style.opacity = (0.55f + 0.15f * Mathf.Sin(t * 2.6f)) * Mathf.Clamp01(t / 0.5f);

            float seal = shortMotion ? 1f : Mathf.Clamp01((t - ResultSealAt) / 0.22f);
            _resultSeal.style.opacity = seal;
            _resultSeal.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.9f, 1f, seal * seal));
            if (!_resultStamped && (shortMotion || t >= ResultSealAt + 0.2f))
            {
                _resultStamped = true;
                _path._audio.Play(Sounds.Cork);
            }

            for (int i = 0; i < _resultMedals.Length; i++)
            {
                float at = shortMotion ? 0f : ResultStarsFrom + ResultStarEvery * i;
                VisualElement medal = _resultMedals[i];
                if (i < _resultStars && t >= at)
                {
                    if (_resultLit <= i)
                    {
                        _resultLit = i + 1;
                        medal.AddToClassList(MedalOnClass);
                        _path._audio.Play(Sounds.Helper);
                        if (!shortMotion)
                        {
                            Vector2 middle = medal.ChangeCoordinatesTo(_resultBoard, medal.contentRect.center);
                            _resultSparks.Burst(middle, 40, 180f, 560f, 0.5f, 1.05f, 12f, 28f, Gold, 2.6f, 120f);
                            _resultSparks.Emit(middle, Vector2.zero, 0.3f, 220f, new Color(1f, 0.95f, 0.8f, 1f));
                        }
                    }

                    float pop = shortMotion ? 1f : Mathf.Clamp01((t - at) / 0.32f);
                    medal.style.scale = new Scale(Vector3.one * Mathf.LerpUnclamped(1.45f, 1f, OrderFx.Pop(pop)));
                }
            }

            _resultFireflies.Tick(dt);
            _resultSparks.Tick(dt);
        }

        internal static VisualElement[] Query(VisualElement root, string[] names)
        {
            var found = new VisualElement[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                found[i] = root.Q(names[i]);
            }

            return found;
        }

        internal void ApplyOrderTexts()
        {
            Localization text = _path._ui.Text;
            _path.SetLabel(UiNames.PotionOrderMixesLabel, text.Get(TextKeys.PotionMixes));
            _path.SetLabel(UiNames.PotionOrderUndoLabel, text.Get(TextKeys.OrderUndo));
            _path.SetLabel(UiNames.PotionOrderHintLabel, text.Get(TextKeys.OrderHint));
            _path.SetLabel(UiNames.PotionOrderSheetTitle, text.Get(TextKeys.PotionMixesTitle));
            _path.SetLabel(UiNames.PotionOrderSheetRule, text.Get(TextKeys.PotionMixesRule));
            _path.SetLabel(UiNames.PotionOrderSheetYield, text.Get(TextKeys.PotionMixesYield));
            _path.SetLabel(UiNames.PotionOrderSheetCloseLabel, text.Get(TextKeys.PotionMixesClose));
            _orderField.Board.Query<Label>(className: PathPresenter.PlusClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixPlus));
            _orderField.Board.Query<Label>(className: PathPresenter.ArrowClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixArrow));
            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            for (int i = 0; i < OrderMixRows.Length && i < recipes.Count; i++)
            {
                _path.SetLabel(OrderMixNameLabels[i], text.Get(PathPresenter.MixNames[recipes[i].Result]));
                _path._root.Q(OrderMixRows[i]).tooltip = _path.RowAbout(i);
            }

            _path.SetLabel(UiNames.PotionPauseTitle, text.Get(TextKeys.OrderPause));
            _path.SetLabel(UiNames.PotionPauseResumeLabel, text.Get(TextKeys.Resume));
            _path.SetLabel(UiNames.PotionPauseRestartLabel, text.Get(TextKeys.OrderRestartStage));
            _path.SetLabel(UiNames.PotionPauseNote, text.Get(TextKeys.OrderResetBody));
            _path.SetLabel(UiNames.PotionPauseHomeLabel, text.Get(TextKeys.EntryBack));
            _path._ritual.ApplyRitualTexts();
            _orderShown = null;
            _noticeShown = null;
        }

        internal void DescribeOrder(StringBuilder line)
        {
            PotionOrder order = _path._course.Order;
            line.Append("; order ").Append(OrderSnapshot.PhaseName(order.Phase)).Append(' ').Append(order.Screen);
            if (order.Field != null)
            {
                FreeField field = order.Field;
                line.Append(' ').Append(order.Card.Brews[order.BatchIndex].Id).Append(' ').Append(field.Position)
                    .Append(", selected ").Append(field.Puzzle.Selected.ToString(CultureInfo.InvariantCulture))
                    .Append(", undo ").Append(field.History.Count.ToString(CultureInfo.InvariantCulture));
            }

            line.Append(", done ").Append(string.Join(",", order.Completed)).Append(", stars ").Append(string.Join(",", order.Stars))
                .Append(", hints left ").Append(order.HintsLeft.ToString(CultureInfo.InvariantCulture))
                .Append(", cauldron ").Append(string.Join(",", order.Poured));
            if (order.Sealed)
            {
                line.Append(", brewed");
            }

            if (_pauseShown)
            {
                line.Append(", paused");
            }

            if (order.LoadFailed)
            {
                line.Append(", E1");
            }

            if (order.SaveFailed)
            {
                line.Append(", SAVE FAILED");
            }
        }
    }
}
