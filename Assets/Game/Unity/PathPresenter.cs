using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class PathPresenter
    {
        internal readonly OrderPresenter _orders;
        internal readonly RitualPresenter _ritual;
        internal readonly SpellPresenter _spell;

        internal readonly ShopPresenter _shopView;

        private const string DefaultProfile = "first-potion-01";
        private const string SavesFolder = "review-nav";

        private const string OnClass = "entry-on";
        private const string CompactClass = "entry-compact";
        private const string NarrowClass = "potion-narrow";
        private const string ShortMotionClass = "entry-short";
        private const string PairClass = "potion-card-pair";
        private const string AlertClass = "potion-card-alert";
        private const string PrimaryClass = "potion-skin-primary";
        private const string SecondaryClass = "potion-skin-secondary";
        private const string PanelClass = "potion-panel";
        internal const string PlusClass = "potion-mix-plus";
        internal const string ArrowClass = "potion-mix-arrow";

        private const string OursClass = "potion-mix-ours";

        private const float RegularWidth = 360f;
        private const float NarrowWidth = 320f;
        private const float ShortestHeight = 640f;
        private const float CompactBelow = 700f;
        private const float HeroMax = 330f;
        private const float HeroRoom = 368f;
        internal const float PointsPerUnit = 3f;

        private const int DiscoveryStep = -2;
        private const string CheckClass = "ov-chip-check";
        private const string TickClass = "ov-chip-tick";
        private const string PulseClass = "ov-chip-pulse";
        private const float NarrowBelowDp = 340f;
        private const float DensityBase = 160f;

        private const long SwitchMs = 160;

        private const float HandIn = 0.12f;
        private const float HandMove = 0.5f;
        private const float HandOut = 0.2f;
        internal const float HandStill = 0.8f;
        internal const float HandHeight = 56f;

        private const float NameFootInset = 10f;
        private const float HandTilt = 22f;
        private const float HandReach = 18f;
        private const float HandOnVessel = 0.92f;
        internal const float RingSize = 30f;

        internal const float CauldronHandHeight = 50f;
        private const float CauldronTipIn = 20f;
        private const float CauldronTipDown = 8f;
        internal const float ButtonHandHeight = 48f;

        internal const float ButtonTipDown = 0.22f;

        private const int PlateOrder = -45;
        private const float FirstPlateRadius = 14f;
        internal const float SecondPlateRadius = 13f;
        internal const float PlateRim = 1f;
        internal const float PlateTexels = 4f;

        private const string LineHeight = "<line-height=1.3em>";

        private static readonly string[] FirstSteps = { TextKeys.PotionT1, TextKeys.PotionT2, TextKeys.PotionT3, TextKeys.PotionT4 };
        private static readonly string[] FirstHelps = { TextKeys.PotionT1Help, TextKeys.PotionT2Help, TextKeys.PotionT3Help, TextKeys.PotionT4Help };
        private static readonly string[] FirstLabels = { UiNames.PotionVessel0, UiNames.PotionVessel1, UiNames.PotionVessel2 };
        private static readonly string[] FirstLabelTexts = { TextKeys.PotionVessel0, TextKeys.PotionVessel1, TextKeys.PotionVessel2 };
        private static readonly string[] SecondSteps = { TextKeys.BottleB1, TextKeys.BottleB2, TextKeys.BottleB3, TextKeys.BottleB4, TextKeys.BottleB5, TextKeys.BottleB6 };
        private static readonly string[] SecondHelps = { TextKeys.BottleB1Help, TextKeys.BottleB2Help, TextKeys.BottleB3Help, TextKeys.BottleB4Help, TextKeys.BottleB5Help, TextKeys.BottleB6Help };
        private static readonly string[] SecondLabels = { UiNames.PotionBottleVessel0, UiNames.PotionBottleVessel1, UiNames.PotionBottleVessel2, UiNames.PotionBottleVessel3 };
        private static readonly string[] SecondLabelTexts = { TextKeys.BottleLayers, TextKeys.PotionVessel0, TextKeys.BottleEmpty, TextKeys.PotionVessel2 };
        private static readonly string[] Speeches = { TextKeys.PotionSpeech2, TextKeys.PotionSpeech3, TextKeys.PotionSpeech4 };
        internal static readonly string[] ColorNames = { TextKeys.Color0, TextKeys.Color1, TextKeys.Color2, TextKeys.Color3, TextKeys.Color4, TextKeys.Color5 };
        internal static readonly string[] MixNames = { null, null, null, TextKeys.PotionMix3, TextKeys.PotionMix4, TextKeys.PotionMix5 };
        private static readonly string[] MixRows = { UiNames.PotionMix0, UiNames.PotionMix1, UiNames.PotionMix2 };
        private static readonly string[] MixNameLabels = { UiNames.PotionMix0Name, UiNames.PotionMix1Name, UiNames.PotionMix2Name };
        private static readonly string[][] MixChips =
        {
            new[] { UiNames.PotionMix0A, UiNames.PotionMix0B, UiNames.PotionMix0C },
            new[] { UiNames.PotionMix1A, UiNames.PotionMix1B, UiNames.PotionMix1C },
            new[] { UiNames.PotionMix2A, UiNames.PotionMix2B, UiNames.PotionMix2C },
        };

        private static readonly string[] ThirdSteps = { TextKeys.CauldronC1, TextKeys.CauldronC2, TextKeys.CauldronC3, TextKeys.CauldronC4, TextKeys.CauldronC5, TextKeys.CauldronC6 };
        private static readonly string[] ThirdLabels = { UiNames.PotionCauldronVessel0, UiNames.PotionCauldronVessel1, UiNames.PotionCauldronVessel2, UiNames.PotionCauldronVessel3 };
        private static readonly string[] ThirdLabelTexts = { TextKeys.CauldronRed, TextKeys.CauldronBlue, TextKeys.CauldronPot, TextKeys.CauldronEssence };
        private static readonly string[] ThirdMixRows = { UiNames.PotionCauldronMix0, UiNames.PotionCauldronMix1, UiNames.PotionCauldronMix2 };
        private static readonly string[] ThirdMixNameLabels = { UiNames.PotionCauldronMix0Name, UiNames.PotionCauldronMix1Name, UiNames.PotionCauldronMix2Name };
        private static readonly string[][] ThirdMixChips =
        {
            new[] { UiNames.PotionCauldronMix0A, UiNames.PotionCauldronMix0B, UiNames.PotionCauldronMix0C },
            new[] { UiNames.PotionCauldronMix1A, UiNames.PotionCauldronMix1B, UiNames.PotionCauldronMix1C },
            new[] { UiNames.PotionCauldronMix2A, UiNames.PotionCauldronMix2B, UiNames.PotionCauldronMix2C },
        };
        private static readonly string[] PreviewChips = { UiNames.PotionCauldronPreviewA, UiNames.PotionCauldronPreviewB, UiNames.PotionCauldronPreviewC };

        internal readonly VisualElement _root;
        private readonly VisualElement _host;
        private readonly VisualElement _safe;
        internal readonly VisualElement _bg;

        private readonly Bubbles _bgBubbles = new Bubbles(21);
        private readonly BubbleField _bgBubbleField;
        private readonly VisualElement _menu;
        private readonly VisualElement _story;
        internal readonly VisualElement _card;
        private readonly VisualElement[] _boards;
        private readonly VisualElement _letter;
        private readonly VisualElement _speech;
        private readonly VisualElement _shop;
        private readonly VisualElement _cardJasper;
        private readonly Button _cardAgain;
        private readonly Button _cardHome;
        private readonly Button _mixesOpen;
        private readonly VisualElement _mixes;
        private readonly Label _stepCard;
        private readonly Button _cauldronMixes;
        private readonly VisualElement _sheet;
        private readonly Button _sheetLearned;
        private readonly Button _sheetClose;
        private readonly VisualElement _preview;
        private readonly Field _first;
        internal readonly Field _second;
        private readonly Field _third;
        internal readonly PotionCourse _course;
        internal readonly GameModel _game;
        internal readonly UiView _ui;
        internal readonly IAudio _audio;
        private readonly Func<Rect, Rect> _toWorld;
        private readonly Camera _camera;
        private readonly Material _material;
        private readonly Vector2? _viewport;
        internal readonly Sprite _hand;
        internal readonly MadeArt _made;
        internal readonly ContentCatalog _content;
        internal readonly Vector2 _handPivot;

        internal readonly Coach _coach;
        internal readonly VisualElement _coachBoard;
        internal readonly List<Rect> _glowTargets = new List<Rect>();
        internal Field _spotField;
        private int _spotStep = -1;
        private bool _discoverySpotlit;
        internal bool _coachWanted;
        private Face _coachFace;
        private readonly List<LiquidShape> _shapes = new List<LiquidShape>();
        private readonly List<Rect> _places = new List<Rect>();
        private readonly List<Rect> _hits = new List<Rect>();
        private readonly string _showcase = AppStart.Showcase;
        private bool _showcaseShown;
        internal BoardView _board;
        internal Palette _palette;
        internal SpriteRenderer _targetPlate;
        internal SpriteRenderer _selectedPlate;
        internal PotionLayout _layout;
        private Localization _textShown;
        internal Face _face;
        internal object _boardOwner;
        internal Action _boardPourShown;
        private Field _fieldShown;
        private Vector4 _laidOut;
        internal float _laidOutScale;
        internal Rect _placedBound;
        internal int _boardAttempt = -1;
        private int _cardShown = -1;
        private int _stepShown = -1;
        private PotionCue _cueShown = (PotionCue)(-1);
        private int _filledShown = -1;
        private int _spareShown = -1;
        internal float _gesture = -1f;
        private int _gestureTarget = -1;
        private bool _gestureFlip;
        private bool _gestureOnButton;
        private float _gestureHeight;
        internal bool _mixesShown;
        private VisualElement _sheetShown;
        private string _previewShown;
        private bool _mixedShown;
        internal bool _changing;
        private bool _firstLogged;
        private bool _buttonsLogged;
        private bool _drawingStarted;
        private float _drawStartAt;
        private float _drawnAt = -1f;
        private int _fitFrame;
        private int _changeFrame;
        private float _pressAt = -1f;

        public PathPresenter(VisualElement root, PotionCourse course, GameModel game, UiView ui, IAudio audio, Func<Rect, Rect> toWorld, Camera camera, Material material, MadeArt made, ContentCatalog content, ShopTimes shopTimes)
        {
            _content = content;
            _orders = new OrderPresenter(this);
            _ritual = new RitualPresenter(this);
            _spell = new SpellPresenter(this);
            _made = made;
            _root = root;
            _course = course;
            _game = game;
            _ui = ui;
            _audio = audio;
            _toWorld = toWorld;
            _camera = camera;
            _material = material;
            _host = root.Q(UiNames.Potion);
            _safe = root.Q(UiNames.Safe);
            _bg = root.Q(UiNames.PotionBg);
            _menu = root.Q(UiNames.PotionMenuBoard);
            _story = root.Q(UiNames.PotionStoryBoard);
            _card = root.Q(UiNames.PotionCardBoard);
            _first = new Field
            {
                Name = "T",
                Host = course.First,
                Board = root.Q(UiNames.PotionLessonBoard),
                Step = root.Q<Label>(UiNames.PotionStep),
                Heading = root.Q<Label>(UiNames.PotionLessonHeading),
                Chips = OrderPresenter.Query(root, new[] { UiNames.PotionLessonChip0, UiNames.PotionLessonChip1, UiNames.PotionLessonChip2, UiNames.PotionLessonChip3 }),
                Track = OrderPresenter.Query(root, new[] { UiNames.PotionLessonTrack0, UiNames.PotionLessonTrack1, UiNames.PotionLessonTrack2 }),
                Number = 0,
                Progress = root.Q<Label>(UiNames.PotionProgress),
                Words = root.Q<Label>(UiNames.PotionInstruction),
                Hand = root.Q(UiNames.PotionHand),
                Ring = root.Q(UiNames.PotionRing),
                Spec = PotionLayoutSpec.First,
                Steps = FirstSteps,
                Helps = FirstHelps,
                Wrong = TextKeys.PotionWrong,
                ProgressKey = TextKeys.PotionProgress,
            };
            _second = new Field
            {
                Name = "B",
                Host = course.Second,
                Board = root.Q(UiNames.PotionBottleBoard),
                Step = root.Q<Label>(UiNames.PotionBottleStep),
                Heading = root.Q<Label>(UiNames.PotionBottleHeading),
                Chips = OrderPresenter.Query(root, new[] { UiNames.PotionBottleChip0, UiNames.PotionBottleChip1, UiNames.PotionBottleChip2, UiNames.PotionBottleChip3 }),
                Track = OrderPresenter.Query(root, new[] { UiNames.PotionBottleTrack0, UiNames.PotionBottleTrack1, UiNames.PotionBottleTrack2 }),
                Number = 1,
                Progress = root.Q<Label>(UiNames.PotionBottleProgress),
                Words = root.Q<Label>(UiNames.PotionBottleInstruction),
                Hand = root.Q(UiNames.PotionBottleHand),
                Ring = root.Q(UiNames.PotionBottleRing),
                Spec = PotionLayoutSpec.Second,
                Steps = SecondSteps,
                Helps = SecondHelps,
                Wrong = TextKeys.PotionWrong,
                ProgressKey = TextKeys.PotionProgress,
            };

            _third = new Field
            {
                Name = "C",
                Host = course.Third,
                Board = root.Q(UiNames.PotionCauldronBoard),
                Step = root.Q<Label>(UiNames.PotionCauldronStep),
                Heading = root.Q<Label>(UiNames.PotionCauldronHeading),
                Chips = OrderPresenter.Query(root, new[] { UiNames.PotionCauldronChip0, UiNames.PotionCauldronChip1, UiNames.PotionCauldronChip2, UiNames.PotionCauldronChip3 }),
                Track = OrderPresenter.Query(root, new[] { UiNames.PotionCauldronTrack0, UiNames.PotionCauldronTrack1, UiNames.PotionCauldronTrack2 }),
                Number = 2,
                Progress = root.Q<Label>(UiNames.PotionCauldronProgress),
                Words = root.Q<Label>(UiNames.PotionCauldronInstruction),
                Hand = root.Q(UiNames.PotionCauldronHand),
                Ring = root.Q(UiNames.PotionCauldronRing),
                Spec = PotionLayoutSpec.Third,
                Steps = ThirdSteps,
                Helps = ThirdSteps,
                Wrong = TextKeys.CauldronWrong,
                ProgressKey = TextKeys.CauldronProgress,
            };
            _orders.InitOrder(root, course);
            _boards = new[] { _menu, _story, _first.Board, _second.Board, _third.Board, _orders._orderField.Board, _orders._batchBoard, _orders._ritualBoard, _card, _orders._resultBoard };
            _letter = root.Q(UiNames.PotionLetter);
            _speech = root.Q(UiNames.PotionSpeech);
            _shop = root.Q(UiNames.PotionShop);
            _cardJasper = root.Q(UiNames.PotionCardJasper);
            _cardAgain = root.Q<Button>(UiNames.PotionCardAgain);
            _cardHome = root.Q<Button>(UiNames.PotionCardHome);
            _mixesOpen = root.Q<Button>(UiNames.PotionBottleMixes);
            _mixes = root.Q(UiNames.PotionMixes);
            _cauldronMixes = root.Q<Button>(UiNames.PotionCauldronMixes);
            _sheet = root.Q(UiNames.PotionCauldronSheet);
            _sheetLearned = root.Q<Button>(UiNames.PotionCauldronSheetLearned);
            _sheetClose = root.Q<Button>(UiNames.PotionCauldronSheetClose);
            _preview = root.Q(UiNames.PotionCauldronPreview);
            _viewport = AppStart.Viewport;

            _host.Query<Button>().ForEach(b => b.focusable = false);

            _bg.style.backgroundImage = new StyleBackground(_content.Sprite(ArtKeys.WorkbenchRender));
            _bgBubbleField = new BubbleField(_bgBubbles);
            _bg.Add(_bgBubbleField);
            _shop.style.backgroundImage = new StyleBackground(_content.Sprite(ArtKeys.ApothecaryShop));
            _shop.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            root.Q(UiNames.PotionWet).style.backgroundImage = new StyleBackground(_content.Sprite(ArtKeys.JasperWet));
            _cardJasper.style.backgroundImage = new StyleBackground(_content.Sprite(ArtKeys.Cat));
            Paint(PrimaryClass, PotionArt.Primary);
            Paint(SecondaryClass, PotionArt.Secondary);
            Paint(PanelClass, PotionArt.Panel);

            _hand = _content.Sprite(PotionArt.Hand);
            _handPivot = PotionArt.HandPivot;
            foreach (Field field in new[] { _first, _second, _third })
            {
                field.Hand.style.backgroundImage = new StyleBackground(_hand);
                field.Words.EnableInClassList(ScreenHost.HiddenClass, _hand != null);
                if (_hand != null)
                {
                    float height = HandHeight * PointsPerUnit;
                    field.Hand.style.height = height;
                    field.Hand.style.width = height * _hand.rect.width / _hand.rect.height;
                    field.Hand.style.transformOrigin = new TransformOrigin(Length.Percent(_handPivot.x * 100f), Length.Percent(_handPivot.y * 100f));
                }
            }

            _coachBoard = root.Q(UiNames.PotionCoachBoard);
            _coach = new Coach(root.Q(UiNames.PotionCoach), _coachBoard, new[] { root.Q(UiNames.PotionCoachGlow0), root.Q(UiNames.PotionCoachGlow1) }, root.Q(UiNames.PotionCoachCard),
                root.Q<Label>(UiNames.PotionCoachWords), root.Q(UiNames.PotionCoachHand), root.Q(UiNames.PotionCoachRing), _hand, _handPivot);

            foreach (VisualElement[] chips in new[] { _first.Chips, _second.Chips, _third.Chips, _orders._goalChips })
            {
                foreach (VisualElement chip in chips)
                {
                    AddCheck(chip);
                }
            }

            foreach (VisualElement board in _boards)
            {
                board.RemoveFromClassList(OnClass);
                SetInteractive(board, false);
            }

            if (course.First.LoadProblem != null)
            {
                Debug.LogWarning("PathPresenter: T00: " + course.First.LoadProblem);
            }

            if (course.Second.LoadProblem != null)
            {
                Debug.LogWarning("PathPresenter: T01: " + course.Second.LoadProblem);
            }

            if (course.Third.LoadProblem != null)
            {
                Debug.LogWarning("PathPresenter: T02: " + course.Third.LoadProblem);
            }

            if (_hand == null)
            {
                Debug.LogWarning("PathPresenter: no picture of the hand: the field shows the words of each step in its place");
            }

            _shopView = new ShopPresenter(this, root, shopTimes);
            Debug.Log("PathPresenter: starts on " + Describe());
        }

        internal enum Face
        {
            None,
            Menu,
            Story,
            FirstLesson,
            FirstEnd,
            FirstLoad,
            FirstSave,
            Brief,
            SecondLesson,
            SecondEnd,
            SecondLoad,
            SecondSave,
            CauldronBrief,
            ThirdLesson,
            ThirdEnd,
            ThirdLoad,
            ThirdSave,
            OrderRequest,
            OrderField,
            OrderRestart,
            OrderBatch,
            OrderRitual,
            OrderResult,
            OrderLoad,
            OrderSave,
        }

        public bool InApp { get; set; }

        public bool AtMenu => Wanted() == Face.Menu;

        public static string SaveFolder(string root) => Path.Combine(root, SavesFolder, ProfileName(AppStart.Profile ?? DefaultProfile, DefaultProfile));

        private static string ProfileName(string value, string fallback)
        {
            foreach (char c in value)
            {
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_')
                {
                    return fallback;
                }
            }

            return value.Length > 0 ? value : fallback;
        }

        public void Bind(Palette palette, BoardView board)
        {
            _palette = palette;
            _board = board;
            if (!InApp)
            {
                UseBoard();
            }

            _board.PourFinished += OnPourFinished;

            _board.Mixed += () => Log("the mix shows and its sound plays" + (_game.Preferences.Sound ? string.Empty : ", muted by the sound setting"));
            _first.TargetPlate = _made.Keep(Shapes.Plate(palette.GuidePlate, palette.GuideTarget, FirstPlateRadius, PlateRim, PlateTexels));
            _first.SelectedPlate = _made.Keep(Shapes.Plate(palette.GuidePlate, palette.GuideSelected, FirstPlateRadius, PlateRim, PlateTexels));
            _second.TargetPlate = _made.Keep(Shapes.Plate(palette.GuidePlate, palette.GuideTarget, SecondPlateRadius, PlateRim, PlateTexels));
            _second.SelectedPlate = _made.Keep(Shapes.Plate(palette.GuidePlate, palette.GuideSelected, SecondPlateRadius, PlateRim, PlateTexels));
            _third.TargetPlate = _second.TargetPlate;
            _third.SelectedPlate = _second.SelectedPlate;
            _targetPlate = MakePlate("Target plate", _first.TargetPlate);
            _selectedPlate = MakePlate("Selected plate", _first.SelectedPlate);

            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            for (int i = 0; i < MixRows.Length && i < recipes.Count; i++)
            {
                int[] colors = new[] { recipes[i].First, recipes[i].Second, recipes[i].Result };
                for (int c = 0; c < colors.Length; c++)
                {
                    PaintChip(_root.Q(MixChips[i][c]), colors[c]);
                    PaintChip(_root.Q(ThirdMixChips[i][c]), colors[c]);
                }
            }

            _orders.BindOrder(palette);
        }

        public void Tick(float dt)
        {
            if (_showcase != null)
            {
                Showcase();
                return;
            }

            Fit();
            _root.EnableInClassList(ShortMotionClass, _game.Preferences.ShortMotion);

            _shopView.Tick(dt);

            _orders._coachDismissed = _coach.TakeDismissed();
            if (_orders._coachDismissed)
            {
                Log("spotlight put away by a tap beside it");
            }
            if (!ReferenceEquals(_textShown, _ui.Text))
            {
                ApplyTexts();
                _cardShown = -1;
                _stepShown = -1;
            }

            Face wanted = Wanted();
            if (wanted != _face && !_changing)
            {
                Change(wanted);
            }

            if (_face == Face.Story && _cardShown != _course.First.Card)
            {
                ShowCard(true);
            }

            Field field = FieldOf(_face) ?? FieldOf(wanted);
            if (field != null)
            {
                Relay(field);
                ShowLesson(field, dt);
            }
            else
            {
                HideMarks();
            }

            _orders.TickOrder(wanted, dt);

            if (_face != _coachFace)
            {
                _coachFace = _face;
                _discoverySpotlit = false;
            }

            if (!_coachWanted || _orders._pauseShown || _changing || _shopView.Covers)
            {
                _coach.Hide();
                _spotField = null;
            }

            _coachWanted = false;
            _coach.Tick(dt, _game.Preferences.ShortMotion);
            if (!_bg.ClassListContains(ScreenHost.HiddenClass))
            {
                _bgBubbles.Tick(dt, _game.Preferences.ShortMotion);
                _bgBubbleField.MarkDirtyRepaint();
            }

            if (!_firstLogged && _face != Face.None && BoardOf(_face).worldBound.width > 1f)
            {
                _firstLogged = true;
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: the first screen is laid out {0:F2} s after the engine started", Time.realtimeSinceStartup));
            }

            if (_drawingStarted && _drawnAt < 0f && !Shapes.Drawing(_palette))
            {
                _drawnAt = Time.realtimeSinceStartup;
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: the glass is drawn ahead in {0:F2} s, {1:F2} s after the engine started", _drawnAt - _drawStartAt, _drawnAt));
            }

            if (!_drawingStarted && _firstLogged && _palette != null)
            {
                _drawingStarted = true;
                _drawStartAt = Time.realtimeSinceStartup;
                Shapes.DrawAhead(new LiquidShape(FirstPotion.Capacity, Vessel.Flask), _palette);
                Shapes.DrawAhead(new LiquidShape(FirstPotion.Capacity, Vessel.Pear), _palette);
                Shapes.DrawAhead(new LiquidShape(FirstPotion.Capacity, Vessel.Vial), _palette, false, true);

                Shapes.DrawAhead(new LiquidShape(PuzzleState.MixerCapacity, Vessel.Cauldron), _palette, true);
                Shapes.DrawAhead(new LiquidShape(PuzzleState.MixerCapacity, Vessel.Vial), _palette, false, true);
            }

            if (!_buttonsLogged && _face != Face.None && BoardOf(_face).worldBound.width > 1f && _laidOut.z > 0f && Time.frameCount > Math.Max(_fitFrame, _changeFrame) + 2)
            {
                _buttonsLogged = true;
                Debug.Log("PathPresenter: buttons of " + BoardOf(_face).name + " at" + Buttons(BoardOf(_face)));
            }
        }

        public void Begin()
        {
            if (Ready())
            {
                _course.Begin();
                MarkPress();
                Log("begin");
            }
        }

        public void Enter()
        {
            _shopView.Entered();
            UseBoard();
            _boardOwner = null;
            _boardPourShown = null;
            _boardAttempt = -1;
            _placedBound = default;
            _layout = null;
            if (AtMenu)
            {
                _course.Begin();
                MarkPress();
                Log("play from the main menu");
            }
        }

        public void Leave()
        {
            _shopView.Left();
            _ritual.DropOrderGesture();
            CloseMixes(false);
            HideMarks();
            _orders.HideOrderMarks();
            _boardPourShown = null;
            _boardOwner = null;
            _layout = null;
            if (_board != null)
            {
                _board.CompletePour();
                _board.Clear();
                _board.RecipeGhosts = true;
                _board.UseBackdrop(_content.Sprite(ArtKeys.WorkbenchRender));
            }

            Log("to the main menu");
        }

        public string PathStep()
        {
            Localization text = _ui.Text;
            if (_course.Order.Begun || _course.Third.Completed)
            {
                return text.Get(_course.Order.Card.Heading);
            }

            if (_course.Second.Completed)
            {
                return text.Format(TextKeys.PathLesson, 3, 3);
            }

            if (_course.First.Completed)
            {
                return text.Format(TextKeys.PathLesson, 2, 3);
            }

            return _course.First.Screen == PotionScreen.Lesson || _course.First.Screen == PotionScreen.Result ? text.Format(TextKeys.PathLesson, 1, 3) : text.Get(TextKeys.PathStory);
        }

        public void Next()
        {
            if (Ready())
            {
                _course.First.Next();
                MarkPress();
                Log("next");
            }
        }

        public void Skip()
        {
            if (Ready())
            {
                _course.First.Skip();
                MarkPress();
                Log("skip");
            }
        }

        public void Home()
        {
            if (!Ready() || _course.First.SaveFailed || _course.Second.SaveFailed || _course.Third.SaveFailed || _course.Order.SaveFailed || _orders.OrderBusy())
            {
                return;
            }

            CloseMixes(false);
            _ritual.DropOrderGesture();
            _board?.CompletePour();
            _course.Home();
            Log("home");
        }

        public void Help()
        {
            Field field = FieldOf(_face);
            if (Ready() && !_mixesShown && !_orders._pauseShown && field != null && field.Host.Help())
            {
                Log("help");
            }
        }

        public void OpenMixes()
        {
            if (!Ready() || _mixesShown || _orders._pauseShown || (_board != null && _board.Busy))
            {
                return;
            }

            if (_face == Face.SecondLesson && _course.Second.CanShowMixes)
            {
                ShowSheet(_mixes, _second);
                Log("mixes open");
                _course.Facts?.MixesOpened(SecondPotion.LevelId, -1, false);
                return;
            }

            if (_face == Face.OrderField)
            {
                _orders.OpenOrderMixes();
                return;
            }

            ThirdPotion third = _course.Third;
            if (_face != Face.ThirdLesson || !third.CanShowMixes)
            {
                return;
            }

            third.ShowMixes();
            bool first = third.RecipeOpen;
            for (int i = 0; i < ThirdMixRows.Length; i++)
            {
                bool ours = first && i == third.RecipeRow;
                VisualElement row = _root.Q(ThirdMixRows[i]);
                row.EnableInClassList(OursClass, ours);
                row.tooltip = ours ? _ui.Text.Get(TextKeys.CauldronRecipeAbout) : RowAbout(i);
            }

            _sheetLearned.EnableInClassList(ScreenHost.HiddenClass, !first);
            _sheetClose.EnableInClassList(ScreenHost.HiddenClass, first);
            ShowSheet(_sheet, _third);
            Log(first ? "mixes open, the recipe marked" : "mixes open");
            _course.Facts?.MixesOpened(ThirdPotion.LevelId, -1, first);
        }

        public void CloseMixes()
        {
            CloseMixes(true);
        }

        public void CardMain()
        {
            if (!Ready())
            {
                return;
            }

            FirstPotion first = _course.First;
            SecondPotion second = _course.Second;
            ThirdPotion third = _course.Third;
            switch (_face)
            {
                case Face.FirstEnd:
                    _course.NextLesson();
                    MarkPress();
                    Log("next lesson");
                    break;
                case Face.Brief:
                    second.BeginLesson();
                    MarkPress();
                    Log("to the flasks");
                    break;
                case Face.SecondEnd:
                    _course.NextAfterSecond();
                    MarkPress();
                    Log("next lesson");
                    break;
                case Face.CauldronBrief:
                    third.BeginLesson();
                    MarkPress();
                    Log("to the cauldron");
                    break;
                case Face.ThirdEnd:
                    _course.FirstOrderAfterThird();
                    MarkPress();
                    Log("first order");
                    break;
                case Face.OrderRequest:
                case Face.OrderRestart:
                case Face.OrderLoad:
                case Face.OrderSave:
                    _orders.OrderCardMain();
                    break;
                case Face.ThirdLoad:
                    third.RestartAfterLoadFailure();
                    MarkPress();
                    Log("restart after the save that could not be read");
                    break;
                case Face.ThirdSave:
                {
                        bool saved = third.RetrySave();
                    Log(saved ? "retry saved" : "retry failed: " + third.SaveProblem);
                    break;
                }

                case Face.FirstLoad:
                    first.RestartAfterLoadFailure();
                    MarkPress();
                    Log("restart after the save that could not be read");
                    break;
                case Face.SecondLoad:
                    second.RestartAfterLoadFailure();
                    MarkPress();
                    Log("restart after the save that could not be read");
                    break;
                case Face.FirstSave:
                {
                        bool saved = first.RetrySave();
                    Log(saved ? "retry saved" : "retry failed: " + first.SaveProblem);
                    break;
                }

                case Face.SecondSave:
                {
                        bool saved = second.RetrySave();
                    Log(saved ? "retry saved" : "retry failed: " + second.SaveProblem);
                    break;
                }
            }
        }

        public void CardAgain()
        {
            if (!Ready())
            {
                return;
            }

            if (_face == Face.FirstEnd)
            {
                _course.First.Again();
                MarkPress();
                Log("again");
            }
            else if (_face == Face.SecondEnd)
            {
                _course.Second.Repeat();
                MarkPress();
                Log("again");
            }
            else if (_face == Face.ThirdEnd)
            {
                _course.Third.Repeat();
                MarkPress();
                Log("again");
            }
        }

        public void CardHome()
        {
            if (!Ready())
            {
                return;
            }

            if (_face == Face.FirstLoad)
            {
                _course.First.LeaveLoadFailure();
                Log("menu after the save that could not be read");
                return;
            }

            if (_face == Face.OrderRestart)
            {
                _orders.OrderCardSecond();
                return;
            }

            Home();
        }

        public void ShowSound()
        {
            SetLabel(UiNames.PotionSoundLabel, _ui.Text.Get(_game.Preferences.Sound ? TextKeys.SoundOn : TextKeys.SoundOff));
        }

        public bool Back()
        {
            if (_shopView.Back())
            {
                return true;
            }

            if (_mixesShown)
            {
                CloseMixes(true);
                return true;
            }

            if (_orders.OrderBack(out bool taken))
            {
                return taken;
            }

            switch (_face)
            {
                case Face.Story:
                case Face.FirstLesson:
                case Face.SecondLesson:
                case Face.ThirdLesson:
                    if (_orders._pauseShown)
                    {
                        _orders.HidePause();
                        Log("resume by the back key");
                    }
                    else
                    {
                        _orders.OrderPause();
                    }

                    return true;
                case Face.FirstEnd:
                case Face.Brief:
                case Face.SecondEnd:
                case Face.SecondLoad:
                case Face.CauldronBrief:
                case Face.ThirdEnd:
                case Face.ThirdLoad:
                    Home();
                    return true;
                default:
                    return false;
            }
        }

        public void Suspend()
        {
            _ritual.DropOrderGesture();
            _course.Suspend();
        }

        public void Wire(Wiring wiring, MenuPresenter menu)
        {
            Click(wiring, UiNames.PotionStart, () => Begin());
            Click(wiring, UiNames.PotionNext, () => Next());
            Click(wiring, UiNames.PotionSkip, () => Skip());
            Click(wiring, UiNames.PotionStoryHome, () => Home());
            Click(wiring, UiNames.PotionLessonPause, () => _orders.OrderPause());
            Click(wiring, UiNames.PotionBottlePause, () => _orders.OrderPause());
            Click(wiring, UiNames.PotionHelp, () => Help());
            Click(wiring, UiNames.PotionBottleHelp, () => Help());
            Click(wiring, UiNames.PotionCardMain, () => CardMain());
            Click(wiring, UiNames.PotionCardAgain, () => CardAgain());
            Click(wiring, UiNames.PotionCardHome, () => CardHome());
            Click(wiring, UiNames.PotionBottleMixes, () => OpenMixes());
            Click(wiring, UiNames.PotionMixesClose, () => CloseMixes());
            Click(wiring, UiNames.PotionCauldronPause, () => _orders.OrderPause());
            Click(wiring, UiNames.PotionCauldronHelp, () => Help());
            Click(wiring, UiNames.PotionCauldronMixes, () => OpenMixes());
            Click(wiring, UiNames.PotionCauldronSheetLearned, () => CloseMixes());
            Click(wiring, UiNames.PotionCauldronSheetClose, () => CloseMixes());

            Click(wiring, UiNames.PotionOrderPause, () => _orders.OrderPause());
            Click(wiring, UiNames.PotionOrderMixes, () => OpenMixes());
            Click(wiring, UiNames.PotionOrderUndo, () => _orders.OrderUndo());
            Click(wiring, UiNames.PotionOrderHint, () => _orders.OrderHint());
            Click(wiring, UiNames.PotionOrderSheetClose, () => CloseMixes());
            Click(wiring, UiNames.PotionBatchMain, () => _orders.BatchMain());
            Click(wiring, UiNames.PotionBatchHome, () => Home());
            Click(wiring, UiNames.PotionRitualPause, () => _orders.OrderPause());
            Click(wiring, UiNames.PotionRitualBowl, () => _ritual.BowlTap());
            Click(wiring, UiNames.PotionRitualVial0, () => _ritual.VialTap(0));
            Click(wiring, UiNames.PotionRitualVial1, () => _ritual.VialTap(1));
            Click(wiring, UiNames.PotionRitualVial2, () => _ritual.VialTap(2));
            Click(wiring, UiNames.PotionPauseResume, () => _orders.PauseResume());
            Click(wiring, UiNames.PotionPauseRestart, () => _orders.PauseRestart());
            Click(wiring, UiNames.PotionPauseHome, () => _orders.PauseHome());
            Click(wiring, UiNames.PotionResultNext, () => _orders.ResultNext());
            Click(wiring, UiNames.PotionResultMain, () => _orders.ResultMain());
            Click(wiring, UiNames.PotionResultAgain, () => _orders.ResultAgain());
            _shopView.Wire(wiring);
            wiring.Wired(_root.Q<Button>(UiNames.PotionSound), () =>
            {
                Preferences preferences = _game.Preferences;
                menu.SetPreferences(!preferences.Sound, preferences.Symbols, preferences.ShortMotion, preferences.Language);
                _course.First.SetSound(_game.Preferences.Sound);
                if (_game.Preferences.Sound)
                {
                    _audio.Play(Sounds.Click);
                }

                ShowSound();
                DropFocus();
            });
        }

        private void Click(Wiring wiring, string name, Action action)
        {
            wiring.Click(name, () =>
            {
                action();
                DropFocus();
            });
        }

        public void LoseFocus()
        {
            _orders.LoseFocus();
        }

        public void Dispose()
        {
            _coach.Dispose();
            foreach (SpriteRenderer plate in new[] { _targetPlate, _selectedPlate, _orders._refusedPlate })
            {
                if (plate != null)
                {
                    UnityEngine.Object.Destroy(plate.gameObject);
                }
            }
        }

        public void Press(Vector2 world)
        {
            if (_coach.Swallows || _shopView.Covers)
            {
                return;
            }

            if (_face == Face.OrderField)
            {
                _orders.PressOrder(world);
                return;
            }

            Field field = FieldOf(_face);
            if (field == null || _changing || _mixesShown || _orders._pauseShown || _board == null || _board.Busy || _layout == null || _boardOwner != field.Host)
            {
                return;
            }

            ILessonHost host = field.Host;
            int bottle = _board.BottleAt(world);
            PotionTap tap = host.Tap(bottle);
            switch (tap.Kind)
            {
                case PotionTapKind.Selected:
                    _audio.Play(Sounds.Lift);
                    break;
                case PotionTapKind.Poured:
                    _audio.Play(Sounds.Pour);
                    _board.Pour(tap.Pour, host.Lesson.Puzzle.State);
                    break;
            }

            if (tap.Kind != PotionTapKind.Ignored)
            {
                Log("tap " + bottle.ToString(CultureInfo.InvariantCulture) + " " + tap.Kind + (tap.Kind == PotionTapKind.Poured ? " " + tap.Pour.Quantity.ToString(CultureInfo.InvariantCulture) : string.Empty));
            }

            if (host.SaveFailed)
            {
                Debug.LogWarning("PathPresenter: the save failed: " + (host == _course.Third ? _course.Third.SaveProblem : host == _course.Second ? _course.Second.SaveProblem : _course.First.SaveProblem));
            }
        }

        public void DropFocus()
        {
            _root.panel?.focusController?.focusedElement?.Blur();
        }

        internal bool Ready()
        {
            return !_changing && _face != Face.None;
        }

        private void MarkPress()
        {
            _pressAt = _course.Lesson != null ? Time.realtimeSinceStartup : -1f;
        }

        private void OnPourFinished()
        {
            if (_boardPourShown == null)
            {
                return;
            }

            _boardPourShown();
            Log("pour shown");
        }

        internal void ShowSheet(VisualElement sheet, Field field)
        {
            _mixesShown = true;
            _sheetShown = sheet;
            sheet.RemoveFromClassList(ScreenHost.HiddenClass);
            StopHand(field);
            _buttonsLogged = false;
            _changeFrame = Time.frameCount;
        }

        internal void CloseMixes(bool asked)
        {
            if (!_mixesShown)
            {
                return;
            }

            VisualElement sheet = _sheetShown;
            _mixesShown = false;
            _sheetShown = null;
            sheet.AddToClassList(ScreenHost.HiddenClass);
            if (sheet == _sheet)
            {
                ThirdPotion third = _course.Third;
                bool first = third.RecipeOpen;
                if (asked)
                {
                    third.CloseMixes();
                    Log(first ? "the recipe is seen" + (third.SaveFailed ? ", its save failed: " + third.SaveProblem : string.Empty) : "mixes closed");
                }
                else
                {
                    third.LeaveMixes();
                }

                return;
            }

            if (sheet == _orders._orderSheet)
            {
                if (asked)
                {
                    Log("mixes closed");
                }

                return;
            }

            if (asked)
            {
                _course.Second.Lesson.Hand.Touch();
                Log("mixes closed");
            }
        }

        private Face Wanted()
        {
            FirstPotion first = _course.First;
            SecondPotion second = _course.Second;
            ThirdPotion third = _course.Third;
            bool drawing = _board != null && _board.Busy;
            if (_course.Order.SaveFailed && !drawing && !_orders.OrderBusy())
            {
                return Face.OrderSave;
            }

            if (_course.OnOrder)
            {
                return _orders.OrderFace();
            }

            if (third.SaveFailed && !drawing)
            {
                return Face.ThirdSave;
            }

            if (second.SaveFailed && !drawing)
            {
                return Face.SecondSave;
            }

            if (first.SaveFailed && !drawing)
            {
                return Face.FirstSave;
            }

            if (_course.OnThird)
            {
                switch (third.Screen)
                {
                    case CauldronScreen.Brief:
                        return Face.CauldronBrief;
                    case CauldronScreen.Lesson:
                        return Face.ThirdLesson;
                    case CauldronScreen.Result:
                        return Face.ThirdEnd;
                    default:
                        return Face.ThirdLoad;
                }
            }

            if (_course.OnSecond)
            {
                switch (second.Screen)
                {
                    case BottleScreen.Brief:
                        return Face.Brief;
                    case BottleScreen.Lesson:
                        return Face.SecondLesson;
                    case BottleScreen.Result:
                        return Face.SecondEnd;
                    default:
                        return Face.SecondLoad;
                }
            }

            switch (first.Screen)
            {
                case PotionScreen.Story:
                    return Face.Story;
                case PotionScreen.Lesson:
                    return Face.FirstLesson;
                case PotionScreen.Result:
                    return Face.FirstEnd;
                case PotionScreen.LoadFailed:
                    return Face.FirstLoad;
                default:
                    return Face.Menu;
            }
        }

        private VisualElement BoardOf(Face face)
        {
            switch (face)
            {
                case Face.None:
                    return null;
                case Face.Menu:
                    return _menu;
                case Face.Story:
                    return _story;
                case Face.FirstLesson:
                    return _first.Board;
                case Face.SecondLesson:
                    return _second.Board;
                case Face.ThirdLesson:
                    return _third.Board;
                case Face.OrderField:
                    return _orders._orderField.Board;
                case Face.OrderBatch:
                    return _orders._batchBoard;
                case Face.OrderRitual:
                    return _orders._ritualBoard;
                case Face.OrderResult:
                    return _orders._resultBoard;
                default:
                    return _card;
            }
        }

        internal Field FieldOf(Face face)
        {
            return face == Face.FirstLesson ? _first : face == Face.SecondLesson ? _second : face == Face.ThirdLesson ? _third : null;
        }

        private void Change(Face face)
        {
            VisualElement from = BoardOf(_face);
            VisualElement to = BoardOf(face);
            Field leaving = FieldOf(_face);
            if (leaving != null && leaving != FieldOf(face))
            {
                leaving.HandPlayed = leaving.Host.Lesson.Hand.Shows;
                if (leaving == _third)
                {
                    leaving.RecipePlayed = _course.Third.RecipeHand.Shows;
                }

                StopHand(leaving);
            }

            _orders.LeaveOrderFace(face);
            CloseMixes(false);
            _face = face;
            Prepare(face);
            _bg.EnableInClassList(ScreenHost.HiddenClass, FieldOf(face) != null || face == Face.OrderField);
            _buttonsLogged = false;
            _changeFrame = Time.frameCount;
            Debug.Log("PathPresenter: shows " + to.name + " " + face + (face == Face.Story ? " card " + _course.First.Card.ToString(CultureInfo.InvariantCulture) : string.Empty));
            if ((face == Face.FirstEnd && _course.First.TakeWin()) || (face == Face.SecondEnd && _course.Second.TakeWin()) || (face == Face.ThirdEnd && _course.Third.TakeWin()) || (face == Face.OrderResult && _course.Order.TakeWin()))
            {
                _audio.Play(Sounds.Win);
                Debug.Log("PathPresenter: the win sound plays" + (_game.Preferences.Sound ? string.Empty : ", muted by the sound setting"));
            }

            if (from == to)
            {
                Refade(to);
                return;
            }

            if (from != null)
            {
                SetInteractive(from, false);
                from.RemoveFromClassList(OnClass);
            }

            to.AddToClassList(OnClass);
            if (from == null || _game.Preferences.ShortMotion)
            {
                SetInteractive(to, true);
                return;
            }

            _changing = true;
            SetInteractive(to, false);
            _root.schedule.Execute(() =>
            {
                _changing = false;
                SetInteractive(to, true);
            }).StartingIn(SwitchMs);
        }

        private void Refade(VisualElement board)
        {
            if (_game.Preferences.ShortMotion)
            {
                SetInteractive(board, true);
                return;
            }

            _changing = true;
            SetInteractive(board, false);
            board.RemoveFromClassList(OnClass);
            board.style.transitionDuration = new List<TimeValue> { new TimeValue(0f) };
            _root.schedule.Execute(() =>
            {
                board.style.transitionDuration = StyleKeyword.Null;
                board.AddToClassList(OnClass);
                _root.schedule.Execute(() =>
                {
                    _changing = false;
                    SetInteractive(board, true);
                }).StartingIn(SwitchMs);
            }).StartingIn(16);
        }

        private void Prepare(Face face)
        {
            switch (face)
            {
                case Face.Menu:
                    SetLabel(UiNames.PotionStartLabel, _ui.Text.Get(StartText(_course.StartKind)));
                    ShowSound();
                    break;
                case Face.Story:
                    ShowCard(false);
                    break;
                case Face.FirstLesson:
                case Face.SecondLesson:
                case Face.ThirdLesson:
                    _stepShown = -1;
                    _previewShown = null;
                    break;
                case Face.OrderField:
                case Face.OrderBatch:
                case Face.OrderRitual:
                case Face.OrderResult:
                    _orders.PrepareOrder(face);
                    break;
                case Face.None:
                    break;
                default:
                    PrepareCard(face);
                    break;
            }
        }

        private void PrepareCard(Face face)
        {
            bool visitor = face == Face.OrderRequest;
            bool jasper = face == Face.FirstEnd || face == Face.Brief || face == Face.SecondEnd || face == Face.CauldronBrief || face == Face.ThirdEnd;
            bool pair = face == Face.FirstEnd || face == Face.SecondEnd || face == Face.ThirdEnd;
            _card.EnableInClassList(AlertClass, !jasper && !visitor);
            _card.EnableInClassList(PairClass, pair);
            _card.EnableInClassList(OrderPresenter.VisitorClass, visitor);
            _card.EnableInClassList(OrderPresenter.OrderAlertClass, face == Face.OrderRestart || face == Face.OrderLoad || face == Face.OrderSave);
            if (visitor)
            {
                _orders.UseOrderArt();
            }

            _cardJasper.style.backgroundImage = new StyleBackground(visitor ? _orders._visitor : _orders._jasper);
            _orders.ShowVisitorMarks(visitor);
            _cardAgain.EnableInClassList(ScreenHost.HiddenClass, !pair);
            _cardHome.EnableInClassList(ScreenHost.HiddenClass, face == Face.FirstSave || face == Face.SecondSave || face == Face.ThirdSave || face == Face.OrderSave);
            SetLabel(UiNames.PotionCardHomeLabel, _ui.Text.Get(face == Face.OrderRestart ? TextKeys.OrderCancel : TextKeys.EntryBack));
            if (_orders.OrderCardTexts(face, out string orderTitle, out string orderText, out string orderMain))
            {
                SetLabel(UiNames.PotionCardTitle, LineHeight + _ui.Text.Get(orderTitle));
                SetLabel(UiNames.PotionCardText, LineHeight + _ui.Text.Get(orderText));
                SetLabel(UiNames.PotionCardMainLabel, _ui.Text.Get(orderMain));
                return;
            }

            string title;
            string text;
            string main;
            switch (face)
            {
                case Face.FirstEnd:
                    title = TextKeys.PotionResultTitle;
                    text = TextKeys.PotionReaction;
                    main = TextKeys.PotionNextLesson;
                    break;
                case Face.Brief:
                    title = TextKeys.EntryJasper;
                    text = TextKeys.BottleBrief;
                    main = TextKeys.BottleBegin;
                    break;
                case Face.SecondEnd:
                    title = TextKeys.BottleWinTitle;
                    text = TextKeys.BottleWin;
                    main = TextKeys.PotionNextLesson;
                    break;
                case Face.CauldronBrief:
                    title = TextKeys.EntryJasper;
                    text = TextKeys.CauldronBrief;
                    main = TextKeys.CauldronBegin;
                    break;
                case Face.ThirdEnd:
                    title = TextKeys.CauldronWinTitle;
                    text = TextKeys.CauldronWin;
                    main = TextKeys.OrderFirst;
                    break;
                case Face.ThirdLoad:
                    title = TextKeys.PotionLoadTitle;
                    text = TextKeys.CauldronLoadBody;
                    main = TextKeys.PotionLoadRestart;
                    break;
                case Face.FirstLoad:
                    title = TextKeys.PotionLoadTitle;
                    text = TextKeys.PotionLoadBody;
                    main = TextKeys.PotionLoadRestart;
                    break;
                case Face.SecondLoad:
                    title = TextKeys.PotionLoadTitle;
                    text = TextKeys.BottleLoadBody;
                    main = TextKeys.PotionLoadRestart;
                    break;
                case Face.FirstSave:
                    title = TextKeys.PotionSaveTitle;
                    text = TextKeys.PotionSaveBody;
                    main = TextKeys.PotionSaveRetry;
                    break;
                default:
                    title = TextKeys.PotionSaveTitle;
                    text = TextKeys.BottleSaveBody;
                    main = TextKeys.PotionSaveRetry;
                    break;
            }

            SetLabel(UiNames.PotionCardTitle, LineHeight + _ui.Text.Get(title));
            SetLabel(UiNames.PotionCardText, LineHeight + _ui.Text.Get(text));
            SetLabel(UiNames.PotionCardMainLabel, _ui.Text.Get(main));
        }

        private static string StartText(CourseStart start)
        {
            switch (start)
            {
                case CourseStart.Begin:
                    return TextKeys.EntryStart;
                case CourseStart.Next:
                    return TextKeys.PotionNextLesson;
                case CourseStart.Repeat:
                    return TextKeys.PotionRepeat;
                case CourseStart.Order:
                    return TextKeys.OrderFirst;
                default:
                    return TextKeys.PotionContinue;
            }
        }

        private void ShowCard(bool fade)
        {
            int card = _course.First.Card;
            bool first = card <= 1;
            _letter.EnableInClassList(ScreenHost.HiddenClass, !first);
            _speech.EnableInClassList(ScreenHost.HiddenClass, first);
            if (!first)
            {
                SetLabel(UiNames.PotionSpeechText, LineHeight + _ui.Text.Get(Speeches[Mathf.Clamp(card - 2, 0, Speeches.Length - 1)]));
            }

            SetLabel(UiNames.PotionNextLabel, _ui.Text.Get(first ? TextKeys.PotionEnter : card >= FirstPotion.Cards ? TextKeys.PotionHelpJasper : TextKeys.PotionNext));
            bool again = fade && _cardShown >= 0 && _cardShown != card;
            _cardShown = card;
            if (again)
            {
                Debug.Log("PathPresenter: card " + card.ToString(CultureInfo.InvariantCulture));
                Refade(_story);
            }
        }

        internal void Relay(Field field)
        {
            ILessonHost host = field.Host;
            Relay(field, host, host.Lesson.Puzzle.State, host.Attempt, host.PourShown);
        }

        internal void Relay(Field field, object owner, PuzzleState state, int key, Action pourShown)
        {
            if (_board == null)
            {
                return;
            }

            if (_boardOwner != owner || _boardAttempt != key || _board.Count != state.BottleCount)
            {
                if (Shapes.Drawing(_palette))
                {
                    return;
                }

                _board.Show(state, default);
                _board.Select(-1);
                _board.Hint(-1);
                _board.ShortMotion = _game.Preferences.ShortMotion;
                _boardOwner = owner;
                _boardPourShown = pourShown;
                _boardAttempt = key;
                _placedBound = default;
                _layout = null;
                _targetPlate.sprite = field.TargetPlate;
                _selectedPlate.sprite = field.SelectedPlate;
            }

            Rect bound = field.Board.worldBound;
            if (float.IsNaN(bound.width) || bound.width < 1f || bound == _placedBound)
            {
                return;
            }

            _board.CompletePour();
            _placedBound = bound;
            _shapes.Clear();
            for (int b = 0; b < _board.Count; b++)
            {
                _shapes.Add(_board.ShapeOf(b));
            }

            _layout = PotionLayout.Of(_shapes, _laidOut.z, _laidOut.w, field.Spec);
            _places.Clear();
            _hits.Clear();
            for (int b = 0; b < _shapes.Count; b++)
            {
                float height = (_shapes[b].Rim + Shapes.RimHalfHeight + Shapes.Line + 0.05f) * _layout.Scale;
                float bottom = _layout.Base + (Shapes.Wall + Shapes.Line) * _layout.Scale;
                _places.Add(World(field, new BoxU(_layout.Centers[b] - _layout.Slot / 2f, bottom - height, _layout.Slot, height)));
                _hits.Add(World(field, _layout.Hits[b]));
            }

            _board.Place(_places);
            _board.UseHitRects(_hits);
            _board.MotionBounds = World(field, _layout.Motion);
            var labels = new StringBuilder();
            for (int b = 0; b < _hits.Count; b++)
            {
                Vector3 screen = _camera.WorldToScreenPoint(new Vector3(_hits[b].center.x, _hits[b].center.y, 0f));
                Vector3 corner = _camera.WorldToScreenPoint(new Vector3(_hits[b].xMax, _hits[b].yMax, 0f));
                Vector3 drawn = _camera.WorldToScreenPoint(_board.Center(b));
                labels.Append(' ').Append(b).Append('=').Append(Mathf.RoundToInt(screen.x)).Append(',').Append(Mathf.RoundToInt(_camera.pixelHeight - screen.y))
                    .Append(" (tap ").Append(Mathf.RoundToInt(2f * (corner.x - screen.x))).Append('x').Append(Mathf.RoundToInt(2f * (corner.y - screen.y)))
                    .Append(", drawn ").Append(Mathf.RoundToInt(drawn.x)).Append(',').Append(Mathf.RoundToInt(_camera.pixelHeight - drawn.y)).Append(')');
            }

            Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: field of {0} {1:F1}x{2:F1} units, scale {3:F2}, base {4:F1}; vessels at{5}", field.Board.name, _layout.Width, _layout.Height, _layout.Scale, _layout.Base, labels));
        }

        private void ShowLesson(Field field, float dt)
        {
            ILessonHost host = field.Host;
            GuidedLesson lesson = host.Lesson;
            int step = host.OnLesson ? lesson.Step : 0;
            PotionCue cue = lesson.Cue;
            int filled = lesson.FilledShown;
            int spare = field == _second && _course.Second.SpareShown ? 1 : 0;

            bool discovering = field == _third && _course.Third.Discovering;
            int wordsOf = discovering ? -2 : step;
            if (field != _fieldShown || wordsOf != _stepShown || cue != _cueShown || filled != _filledShown || spare != _spareShown)
            {
                if (field == _fieldShown && wordsOf != _stepShown && _stepShown >= 0)
                {
                    Log("step " + field.Name + step.ToString(CultureInfo.InvariantCulture));
                }

                _fieldShown = field;
                _stepShown = wordsOf;
                _cueShown = cue;
                _filledShown = filled;
                _spareShown = spare;
                if (discovering)
                {
                    field.Words.text = LineHeight + _ui.Text.Get(TextKeys.CauldronFind);
                    field.Hand.tooltip = _ui.Text.Get(TextKeys.CauldronFind);

                    field.Step.text = _ui.Text.Format(TextKeys.PotionStep, 1, lesson.Steps);
                }
                else if (step > 0)
                {
                    string stepText = _ui.Text.Format(TextKeys.PotionStep, step, lesson.Steps);
                    if (field.Step != null)
                    {
                        field.Step.text = stepText;
                    }

                    string key = cue == PotionCue.Wrong ? field.Wrong : cue == PotionCue.Help ? field.Helps[step - 1] : field.Steps[step - 1];
                    field.Words.text = LineHeight + _ui.Text.Get(key);
                    field.Hand.tooltip = _ui.Text.Get(field.Steps[step - 1]);
                }

                field.Progress.text = _ui.Text.Get(TextKeys.OrderRecipeRule);
                ShowLessonRecipe(field, lesson.Puzzle.State, lesson.Goal, filled);
                field.Heading.text = _ui.Text.Format(TextKeys.PathLesson, field.Number + 1, LessonCount);
                _orders.ShowTrack(field.Track, field.Number, field.Number);
                if (field == _second)
                {
                    SetLabel(SecondLabels[SecondPotion.Spare], _ui.Text.Get(spare == 1 ? TextKeys.BottleSpare : TextKeys.BottleEmpty));
                }
            }

            bool busy = _board != null && _board.Busy;
            if (field == _second)
            {
                _mixesOpen.SetEnabled(_course.Second.CanShowMixes && !busy);
            }

            if (field == _third)
            {
                ThirdPotion third = _course.Third;
                _cauldronMixes.SetEnabled(third.OnLesson && !lesson.Moving && !third.SaveFailed && !busy);
                ShowPreview(field, busy);
                ShowMixed();
            }

            if (_layout == null || _board == null || _board.Count == 0 || _boardOwner != host)
            {
                Plate(_targetPlate, -1, field);
                Plate(_selectedPlate, -1, field);
                StopHand(field);
                return;
            }

            if (_pressAt >= 0f && FieldOf(_face) == field && !_changing)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: the field shows {0:F0} ms after the press", (Time.realtimeSinceStartup - _pressAt) * 1000f));
                _pressAt = -1f;
            }

            bool still = !lesson.Moving && !_board.Busy && step > 0 && !host.SaveFailed;
            int required = still && !discovering ? lesson.Required : -1;
            int selected = still && !discovering ? lesson.Puzzle.Selected : -1;
            Plate(_targetPlate, required, field);
            Plate(_selectedPlate, selected, field);
            CoachLesson(field, step, still, discovering, filled);
            PlayHand(field, still, dt);
        }

        private void ShowLessonRecipe(Field field, PuzzleState state, int goal, int filled)
        {
            int capacity = goal >= 0 ? state.Capacity(goal) : 0;
            for (int i = 0; i < field.Chips.Length; i++)
            {
                VisualElement chip = field.Chips[i];
                bool shown = i < capacity;
                chip.EnableInClassList(ScreenHost.HiddenClass, !shown);
                if (!shown)
                {
                    continue;
                }

                PaintChip(chip, state.RecipeAt(goal, i));
                chip.EnableInClassList(OrderPresenter.NextChipClass, i == filled);
                chip.EnableInClassList(OrderPresenter.InChipClass, i < filled);
            }
        }

        private void ShowPreview(Field field, bool busy)
        {
            ThirdPotion third = _course.Third;
            var preview = default(MixPreview);
            bool shown = FieldOf(_face) == field && !_changing && !busy && !_mixesShown && third.Preview(out preview);
            string key = shown ? string.Format(CultureInfo.InvariantCulture, "{0}+{1}={2}x{3}", preview.Recipe.First, preview.Recipe.Second, preview.Recipe.Result, preview.Portions) : string.Empty;
            if (key == _previewShown)
            {
                return;
            }

            _previewShown = key;
            _preview.EnableInClassList(ScreenHost.HiddenClass, !shown);
            if (!shown)
            {
                return;
            }

            int[] colors = new[] { preview.Recipe.First, preview.Recipe.Second, preview.Recipe.Result };
            for (int i = 0; i < PreviewChips.Length; i++)
            {
                PaintChip(_root.Q(PreviewChips[i]), colors[i]);
            }

            SetLabel(UiNames.PotionCauldronPreviewAmount, _ui.Text.Format(TextKeys.CauldronPreviewAmount, preview.Portions));
            _preview.tooltip = _ui.Text.Get(TextKeys.CauldronPreviewAbout);
            Log("preview " + key);
        }

        private void ShowMixed()
        {
            PuzzleState state = _course.Third.Lesson.Puzzle.State;
            bool mixed = state.Size(ThirdPotion.Cauldron) > 0 && !PuzzleState.IsPrimary(state.TopColor(ThirdPotion.Cauldron));
            if (mixed == _mixedShown)
            {
                return;
            }

            _mixedShown = mixed;
            _root.Q(ThirdLabels[ThirdPotion.Cauldron]).tooltip = mixed ? _ui.Text.Get(TextKeys.CauldronMixed) : string.Empty;
        }

        private void PlayHand(Field field, bool still, float dt)
        {
            bool onButton = field == _third && _course.Third.Discovering;
            LessonHand hand = onButton ? _course.Third.RecipeHand : field.Host.Lesson.Hand;
            int logged = onButton ? field.RecipeLogged : field.HandLogged;
            if (hand.Shows != logged)
            {
                if (onButton)
                {
                    field.RecipeLogged = hand.Shows;
                }
                else
                {
                    field.HandLogged = hand.Shows;
                }

                Log("hand " + hand.Reason + " on " + (onButton ? "mixes" : hand.Target.ToString(CultureInfo.InvariantCulture)));
            }

            if (!still || _mixesShown || field.Host.SaveFailed)
            {
                Played(field, onButton, hand.Shows);
                StopHand(field);
                return;
            }

            if (FieldOf(_face) != field || _changing)
            {
                return;
            }

            field.Host.Wait(dt);
            int played = onButton ? field.RecipePlayed : field.HandPlayed;

            if (_coach.SpotlightUp && _spotField == field)
            {
                Played(field, onButton, hand.Shows);
                StopHand(field);
                return;
            }

            if (hand.Shows != played && _hand != null)
            {
                Played(field, onButton, hand.Shows);

                if (!onButton && hand.Reason == HandReason.Teach && hand.Target >= 0 && hand.Target < _layout.Outlines.Count)
                {
                    int step = field.Host.Lesson.Step;
                    string words = step > 0 && step <= field.Steps.Length ? _ui.Text.Get(field.Steps[step - 1]) : null;
                    float height = (IsCauldron(hand.Target) ? CauldronHandHeight : HandHeight) * PointsPerUnit;
                    Spot(field, step, new[] { NamedVesselRect(field, hand.Target) }, words, VesselTip(hand.Target) * PointsPerUnit, null, height);
                    return;
                }

                StartGesture(field, hand.Target, onButton);
            }

            DrawGesture(field, dt);
        }

        internal void StartGesture(Field field, int target, bool onButton)
        {
            _gesture = 0f;
            _gestureTarget = target;
            _gestureOnButton = onButton;
            if (onButton)
            {
                _gestureFlip = true;
                _gestureHeight = ButtonHandHeight;
            }
            else
            {
                BoxU box = _layout.Vessels[_gestureTarget];
                _gestureFlip = box.X + box.Width / 2f > _layout.Width / 2f;
                _gestureHeight = IsCauldron(_gestureTarget) ? CauldronHandHeight : HandHeight;
            }

            field.Hand.style.height = _gestureHeight * PointsPerUnit;
            field.Hand.style.width = _gestureHeight * PointsPerUnit * _hand.rect.width / _hand.rect.height;
        }

        internal void DrawGesture(Field field, float dt)
        {
            if (_gesture < 0f || _gestureTarget < 0)
            {
                return;
            }

            _gesture += dt;
            bool shortMotion = _game.Preferences.ShortMotion;
            float whole = shortMotion ? HandStill : HandIn + HandMove + HandOut;
            if (_gesture >= whole)
            {
                StopHand(field);
                return;
            }

            Vector2 tip = Fingertip();
            float tilt = HandTilt * Mathf.Deg2Rad;
            var arm = new Vector2((_gestureFlip ? -1f : 1f) * Mathf.Sin(tilt), Mathf.Cos(tilt));
            float opacity;
            float travel;
            float ring = -1f;
            if (shortMotion)
            {
                opacity = 1f;
                travel = 0f;
            }
            else if (_gesture < HandIn)
            {
                opacity = _gesture / HandIn;
                travel = 1f;
            }
            else if (_gesture < HandIn + HandMove)
            {
                float t = (_gesture - HandIn) / HandMove;
                opacity = 1f;
                travel = 1f - (1f - (1f - t) * (1f - t));
                ring = t;
            }
            else
            {
                opacity = 1f - (_gesture - HandIn - HandMove) / HandOut;
                travel = 0f;
                ring = 1f;
            }

            Vector2 at = tip + arm * (HandReach * travel);
            VisualElement h = field.Hand;
            float width = _gestureHeight * _hand.rect.width / _hand.rect.height;
            h.RemoveFromClassList(ScreenHost.HiddenClass);
            h.style.left = (at.x - _handPivot.x * width) * PointsPerUnit;
            h.style.top = (at.y - _handPivot.y * _gestureHeight) * PointsPerUnit;
            h.style.rotate = new Rotate(new Angle(_gestureFlip ? HandTilt : -HandTilt, AngleUnit.Degree));
            h.style.scale = new Scale(new Vector3(_gestureFlip ? -1f : 1f, 1f, 1f));
            h.style.opacity = opacity;

            VisualElement r = field.Ring;
            r.EnableInClassList(ScreenHost.HiddenClass, ring < 0f);
            if (ring >= 0f)
            {
                float size = RingSize * Mathf.Lerp(0.35f, 1f, ring);
                r.style.left = (tip.x - size / 2f) * PointsPerUnit;
                r.style.top = (tip.y - size / 2f) * PointsPerUnit;
                r.style.width = size * PointsPerUnit;
                r.style.height = size * PointsPerUnit;
                r.style.opacity = Mathf.Min(opacity, 1f - 0.6f * ring);
            }
        }

        internal void StopHand(Field field)
        {
            _gesture = -1f;
            _gestureTarget = -1;
            field.Hand.AddToClassList(ScreenHost.HiddenClass);
            field.Ring.AddToClassList(ScreenHost.HiddenClass);
        }

        private static void Played(Field field, bool onButton, int shows)
        {
            if (onButton)
            {
                field.RecipePlayed = shows;
            }
            else
            {
                field.HandPlayed = shows;
            }
        }

        private Vector2 Fingertip()
        {
            return _gestureOnButton ? MixesTip() : VesselTip(_gestureTarget);
        }

        private Vector2 MixesTip()
        {
            Rect rect = _cauldronMixes.contentRect;
            Vector2 tile = _cauldronMixes.ChangeCoordinatesTo(_third.Board, new Vector2(rect.center.x, rect.yMin + rect.height * ButtonTipDown));
            return new Vector2(tile.x / PointsPerUnit, tile.y / PointsPerUnit);
        }

        internal Vector2 VesselTip(int target)
        {
            BoxU vessel = _layout.Vessels[target];
            if (IsCauldron(target))
            {
                return new Vector2(_layout.Centers[target] - CauldronTipIn, vessel.Y + CauldronTipDown);
            }

            return new Vector2(vessel.X + vessel.Width / 2f, vessel.Y + vessel.Height * HandOnVessel);
        }

        private Rect MixesRect()
        {
            return _cauldronMixes.ChangeCoordinatesTo(_coachBoard, new Rect(Vector2.zero, _cauldronMixes.layout.size));
        }

        internal Rect VesselRect(int vessel)
        {
            BoxU box = _layout.Outlines[vessel];
            return new Rect(box.X * PointsPerUnit, box.Y * PointsPerUnit, box.Width * PointsPerUnit, box.Height * PointsPerUnit);
        }

        private Rect NamedVesselRect(Field field, int vessel)
        {
            Rect rect = VesselRect(vessel);
            string[] names = field == _first ? FirstLabels : field == _second ? SecondLabels : field == _third ? ThirdLabels : null;
            Label name = names != null && vessel < names.Length ? _root.Q<Label>(names[vessel]) : null;
            if (name == null || name.layout.height < 1f || string.IsNullOrEmpty(name.text))
            {
                return rect;
            }

            Rect under = name.ChangeCoordinatesTo(_coachBoard, new Rect(Vector2.zero, name.layout.size));
            return Rect.MinMaxRect(rect.xMin, rect.yMin, rect.xMax, Mathf.Max(rect.yMax, under.yMax - NameFootInset));
        }

        private void CoachLesson(Field field, int step, bool still, bool discovering, int filled)
        {
            if (FieldOf(_face) != field || _changing)
            {
                return;
            }

            _coachWanted = true;
            bool shortMotion = _game.Preferences.ShortMotion;
            if (_targetPlate != null && _targetPlate.enabled)
            {
                _targetPlate.color = new Color(1f, 1f, 1f, _coach.SpotlightUp && _spotField == field ? 0f : 0.4f + 0.6f * _coach.Pulse(shortMotion));
            }

            PulseNext(field.Chips, shortMotion);
            int spotStep = discovering ? DiscoveryStep : step;
            if (_coach.SpotlightUp && (_spotField != field || _spotStep != spotStep || !still || _mixesShown))
            {
                _coach.HideSpotlight();
                _spotField = null;
            }

            if (still && !_coach.SpotlightUp && !_mixesShown && _course.Coaching.ForRecipe(filled))
            {
                Spot(field, step, new[] { _orders.ChipsRect(field.Chips) }, _ui.Text.Get(TextKeys.CoachRecipeChecks), Vector2.zero, null, 0f, false);
            }

            bool tileShown = field == _third && _cauldronMixes.layout.width > 1f;
            if (discovering && still && !_mixesShown && !_discoverySpotlit && tileShown)
            {
                _discoverySpotlit = true;
                Spot(field, DiscoveryStep, new[] { MixesRect() }, _ui.Text.Get(TextKeys.CauldronFind), MixesTip() * PointsPerUnit, null, ButtonHandHeight * PointsPerUnit);
            }

            _glowTargets.Clear();
            if (discovering && still && !_mixesShown && tileShown)
            {
                _glowTargets.Add(MixesRect());
            }

            if (!_coach.SpotlightUp)
            {
                _coach.Glow(_glowTargets);
            }
        }

        private void Spot(Field field, int step, IReadOnlyList<Rect> holes, string words, Vector2 from, Vector2? to, float handHeight, bool passThrough = true)
        {
            _spotField = field;
            _spotStep = step;
            _coach.Spotlight(holes, words, from, to, handHeight, passThrough);
            if (field != null)
            {
                StopHand(field);
            }

            Log("spotlight " + (field != null ? field.Name : "order") + step.ToString(CultureInfo.InvariantCulture));
        }

        internal void PulseNext(VisualElement[] chips, bool shortMotion)
        {
            float opacity = 0.25f + 0.75f * _coach.Pulse(shortMotion);
            foreach (VisualElement chip in chips)
            {
                if (chip.ClassListContains(OrderPresenter.NextChipClass))
                {
                    chip.Q(className: PulseClass).style.opacity = opacity;
                }
            }
        }

        private static void AddCheck(VisualElement chip)
        {
            var pulse = new VisualElement { pickingMode = PickingMode.Ignore };
            pulse.AddToClassList(PulseClass);
            chip.Add(pulse);
            var check = new VisualElement { pickingMode = PickingMode.Ignore };
            check.AddToClassList(CheckClass);
            var tick = new VisualElement { pickingMode = PickingMode.Ignore };
            tick.AddToClassList(TickClass);
            check.Add(tick);
            chip.Add(check);
        }

        internal bool IsCauldron(int vessel)
        {
            return vessel >= 0 && vessel < _shapes.Count && _shapes[vessel].Vessel == Vessel.Cauldron;
        }

        internal void PaintChip(VisualElement chip, int color)
        {
            chip.style.backgroundColor = _palette.Liquid[color];
            chip.Q(className: "potion-chip-sign").style.backgroundImage = new StyleBackground(_made.Keep(Shapes.Symbol(color, _palette.Outline)));
        }

        internal string RowAbout(int row)
        {
            Localization text = _ui.Text;
            MixRecipe recipe = MixTable.Recipes[row];
            return text.Format(TextKeys.PotionMixAbout, text.Get(ColorNames[recipe.First]), text.Get(ColorNames[recipe.Second]), text.Get(ColorNames[recipe.Result]));
        }

        internal void Plate(SpriteRenderer plate, int vessel, Field field)
        {
            Plate(plate, vessel, field, FieldOf(_face) == field);
        }

        internal void Plate(SpriteRenderer plate, int vessel, Field field, bool shown)
        {
            if (plate == null)
            {
                return;
            }

            plate.enabled = vessel >= 0 && shown && _layout != null && vessel < _layout.Outlines.Count;
            if (!plate.enabled)
            {
                return;
            }

            BoxU box = _layout.Outlines[vessel];
            Rect world = World(field, box);
            plate.size = new Vector2(box.Width, box.Height);
            plate.transform.localScale = Vector3.one * (world.width / box.Width);
            plate.transform.position = new Vector3(world.center.x, world.center.y, 0f);
        }

        private void HideMarks()
        {
            if (_targetPlate != null)
            {
                _targetPlate.enabled = false;
                _selectedPlate.enabled = false;
            }
        }

        private void Showcase()
        {
            if (_board == null || _palette == null || _showcaseShown || Shapes.Drawing(_palette) || _root.worldBound.width < 1f)
            {
                return;
            }

            foreach (VisualElement board in _boards)
            {
                board.RemoveFromClassList(OnClass);
            }

            _bg.AddToClassList(ScreenHost.HiddenClass);
            var state = PuzzleState.Decode(_showcase.Replace('_', ' ').Replace('v', '=').Replace('m', '@').Replace('.', '+').Replace(',', ':'), PotionOrder.Capacity);
            _board.ShortMotion = true;
            _board.Show(state, default);
            UseBoard();
            Rect whole = _root.worldBound;
            const int Columns = 3;
            float cellW = whole.width / Columns;
            float cellH = whole.height / 3f;
            var places = new List<Rect>();
            var vessels = new List<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                int column = b % Columns;
                int row = b / Columns;
                places.Add(_toWorld(new Rect(whole.x + (column + 0.12f) * cellW, whole.y + (row + 0.12f) * cellH, cellW * 0.76f, cellH * 0.76f)));
                vessels.Add(b);
            }

            _board.ShowOnly(vessels, places, _content.Sprite(ArtKeys.WorkbenchRender));
            _showcaseShown = true;
            Debug.Log("PathPresenter: showcase of " + state.Encode(PotionOrder.Capacity));
        }

        private void UseBoard()
        {
            if (_board == null)
            {
                return;
            }

            _board.RecipeGhosts = false;
            _board.UseBackdrop(_content.Sprite(ArtKeys.WorkbenchRender));
        }

        internal SpriteRenderer MakePlate(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = _material;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.sortingOrder = PlateOrder;
            renderer.enabled = false;
            return renderer;
        }

        private Rect World(Field field, BoxU box)
        {
            Rect bound = field.Board.worldBound;
            float k = bound.width / _laidOut.z;
            return _toWorld(new Rect(bound.x + box.X * k, bound.y + box.Y * k, box.Width * k, box.Height * k));
        }

        private void ApplyTexts()
        {
            Localization text = _ui.Text;
            _textShown = text;
            SetLabel(UiNames.PotionEyebrow, text.Get(TextKeys.EntryEyebrow));
            SetLabel(UiNames.PotionTitle, text.Get(TextKeys.EntryTitle));
            SetLabel(UiNames.PotionStoryHomeLabel, text.Get(TextKeys.EntryBack));
            SetLabel(UiNames.PotionBottleMixesLabel, text.Get(TextKeys.PotionMixes));
            SetLabel(UiNames.PotionLessonMixesLabel, text.Get(TextKeys.PotionMixes));
            SetLabel(UiNames.PotionLessonUndoLabel, text.Get(TextKeys.OrderUndo));
            SetLabel(UiNames.PotionBottleUndoLabel, text.Get(TextKeys.OrderUndo));
            SetLabel(UiNames.PotionCauldronUndoLabel, text.Get(TextKeys.OrderUndo));
            SetLabel(UiNames.PotionCardHomeLabel, text.Get(TextKeys.EntryBack));
            SetLabel(UiNames.PotionCardAgainLabel, text.Get(TextKeys.PotionAgain));
            SetLabel(UiNames.PotionSkipLabel, text.Get(TextKeys.PotionSkip));
            SetLabel(UiNames.PotionLetterTitle, text.Get(TextKeys.PotionLetterTitle));
            SetLabel(UiNames.PotionLetter0, LineHeight + text.Get(TextKeys.PotionLetter0));
            SetLabel(UiNames.PotionLetter1, LineHeight + text.Get(TextKeys.PotionLetter1));
            SetLabel(UiNames.PotionLetter2, LineHeight + text.Get(TextKeys.PotionLetter2));
            SetLabel(UiNames.PotionName, text.Get(TextKeys.EntryJasper));
            SetLabel(UiNames.PotionGoal, text.Get(TextKeys.PotionGoal));
            SetLabel(UiNames.PotionBottleGoal, text.Get(TextKeys.PotionGoal));
            SetLabel(UiNames.PotionHelpLabel, text.Get(TextKeys.OrderHint));
            SetLabel(UiNames.PotionBottleHelpLabel, text.Get(TextKeys.OrderHint));
            for (int i = 0; i < FirstLabels.Length; i++)
            {
                SetLabel(FirstLabels[i], text.Get(FirstLabelTexts[i]));
            }

            for (int i = 0; i < SecondLabels.Length; i++)
            {
                SetLabel(SecondLabels[i], text.Get(SecondLabelTexts[i]));
            }

            SetLabel(UiNames.PotionMixesTitle, text.Get(TextKeys.PotionMixesTitle));
            SetLabel(UiNames.PotionMixesRule, text.Get(TextKeys.PotionMixesRule));
            SetLabel(UiNames.PotionMixesYield, text.Get(TextKeys.PotionMixesYield));
            SetLabel(UiNames.PotionMixesCloseLabel, text.Get(TextKeys.PotionMixesClose));
            _mixes.Query<Label>(className: PlusClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixPlus));
            _mixes.Query<Label>(className: ArrowClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixArrow));
            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            for (int i = 0; i < MixRows.Length && i < recipes.Count; i++)
            {
                MixRecipe recipe = recipes[i];
                SetLabel(MixNameLabels[i], text.Get(MixNames[recipe.Result]));
                _root.Q(MixRows[i]).tooltip = RowAbout(i);
                SetLabel(ThirdMixNameLabels[i], text.Get(MixNames[recipe.Result]));
                _root.Q(ThirdMixRows[i]).tooltip = RowAbout(i);
            }

            SetLabel(UiNames.PotionCauldronGoal, text.Get(TextKeys.CauldronGoal));
            SetLabel(UiNames.PotionCauldronMixesLabel, text.Get(TextKeys.PotionMixes));
            SetLabel(UiNames.PotionCauldronHelpLabel, text.Get(TextKeys.OrderHint));
            for (int i = 0; i < ThirdLabels.Length; i++)
            {
                SetLabel(ThirdLabels[i], text.Get(ThirdLabelTexts[i]));
            }

            SetLabel(UiNames.PotionCauldronSheetTitle, text.Get(TextKeys.PotionMixesTitle));
            SetLabel(UiNames.PotionCauldronSheetRule, text.Get(TextKeys.PotionMixesRule));
            SetLabel(UiNames.PotionCauldronSheetYield, text.Get(TextKeys.PotionMixesYield));
            SetLabel(UiNames.PotionCauldronSheetLearnedLabel, text.Get(TextKeys.CauldronToFlasks));
            SetLabel(UiNames.PotionCauldronSheetCloseLabel, text.Get(TextKeys.PotionMixesClose));
            SetLabel(UiNames.PotionCauldronPreviewWords, text.Get(TextKeys.CauldronPreview));
            _third.Board.Query<Label>(className: PlusClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixPlus));
            _third.Board.Query<Label>(className: ArrowClass).ForEach(l => l.text = text.Get(TextKeys.PotionMixArrow));
            _previewShown = null;
            _mixedShown = false;
            _root.Q(ThirdLabels[ThirdPotion.Cauldron]).tooltip = string.Empty;
            _orders.ApplyOrderTexts();
            _shopView?.ApplyTexts();

            _spareShown = -1;
            if (_face != Face.None)
            {
                Prepare(_face);
            }
        }

        private void Fit()
        {
            Rect safe = _safe.worldBound;
            Rect whole = _root.worldBound;
            if (float.IsNaN(safe.width) || safe.width < 1f || safe.height < 1f || float.IsNaN(whole.width))
            {
                return;
            }

            float width;
            float height;
            float scale;
            float x;
            float y;
            if (_viewport != null)
            {
                width = _viewport.Value.x;
                height = _viewport.Value.y;
                scale = Mathf.Min(whole.width / width, whole.height / height);
                x = (whole.width - width * scale) / 2f;
                y = (whole.height - height * scale) / 2f;
            }
            else
            {
                width = IsNarrow(safe.width / whole.width) ? NarrowWidth : RegularWidth;
                scale = safe.width / width;
                height = safe.height / scale;
                if (height < ShortestHeight)
                {
                    height = ShortestHeight;
                    scale = safe.height / height;
                }

                x = safe.x - whole.x + (safe.width - width * scale) / 2f;
                y = safe.y - whole.y;
            }

            var laidOut = new Vector4(x, y, width, height);
            if (laidOut == _laidOut && Mathf.Approximately(scale, _laidOutScale))
            {
                return;
            }

            _laidOut = laidOut;
            _laidOutScale = scale;
            foreach (VisualElement board in _boards)
            {
                board.style.left = x;
                board.style.top = y;
                board.style.width = width * PointsPerUnit;
                board.style.height = height * PointsPerUnit;
                board.style.scale = new Scale(new Vector3(scale / PointsPerUnit, scale / PointsPerUnit, 1f));
            }

            _orders._pauseBoard.style.left = x;
            _orders._pauseBoard.style.top = y;
            _orders._pauseBoard.style.width = width * PointsPerUnit;
            _orders._pauseBoard.style.height = height * PointsPerUnit;
            _orders._pauseBoard.style.scale = new Scale(new Vector3(scale / PointsPerUnit, scale / PointsPerUnit, 1f));

            _coachBoard.style.left = x;
            _coachBoard.style.top = y;
            _coachBoard.style.width = width * PointsPerUnit;
            _coachBoard.style.height = height * PointsPerUnit;
            _coachBoard.style.scale = new Scale(new Vector3(scale / PointsPerUnit, scale / PointsPerUnit, 1f));
            _shopView.Fit(x, y, width, height, scale);

            _host.EnableInClassList(CompactClass, height < CompactBelow);
            _host.EnableInClassList(NarrowClass, width < RegularWidth);
            _shop.style.height = Mathf.Min(HeroMax, height - HeroRoom) * PointsPerUnit;
            _placedBound = default;
            _buttonsLogged = false;
            _fitFrame = Time.frameCount;
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: board {0:F1}x{1:F1} units, {2:F3} panel points to a unit, safe area {3:F0}x{4:F0} points of {5:F0}x{6:F0}, screen {7}x{8} at {9:F0} dpi", width, height, scale, safe.width, safe.height, whole.width, whole.height, Screen.width, Screen.height, Screen.dpi));
        }

        internal void Log(string what)
        {
            Debug.Log("PathPresenter: " + what + " -> " + Describe());
        }

        private string Describe()
        {
            FirstPotion first = _course.First;
            SecondPotion second = _course.Second;
            ThirdPotion third = _course.Third;
            var line = new StringBuilder();
            if (_course.OnOrder)
            {
                line.Append("ORDER ").Append(_course.Order.Screen);
            }
            else if (_course.OnThird)
            {
                line.Append("T02 ").Append(third.Screen);
                if (third.Discovering)
                {
                    line.Append(third.RecipeOpen ? " RECIPE" : " DISCOVER");
                }
            }
            else if (_course.OnSecond)
            {
                line.Append("T01 ").Append(second.Screen);
            }
            else
            {
                line.Append("T00 ").Append(first.Screen);
                if (first.Screen == PotionScreen.Story)
                {
                    line.Append(" card ").Append(first.Card.ToString(CultureInfo.InvariantCulture));
                }
            }

            ILessonHost host = _course.Lesson;
            if (host != null && host.Lesson.Step > 0 && !third.Discovering)
            {
                line.Append(' ').Append(host == third ? 'C' : host == second ? 'B' : 'T').Append(host.Lesson.Step.ToString(CultureInfo.InvariantCulture));
            }

            if (_mixesShown)
            {
                line.Append(", mixes open");
            }

            line.Append("; T00 ").Append(PotionSnapshot.PhaseName(first.Phase)).Append(' ').Append(first.AttemptId).Append(' ').Append(first.Puzzle.State.Encode(FirstPotion.Capacity))
                .Append(", selected ").Append(first.Puzzle.Selected.ToString(CultureInfo.InvariantCulture));
            if (first.Completed)
            {
                line.Append(", t00_completed");
            }

            if (first.SaveFailed)
            {
                line.Append(", SAVE FAILED");
            }

            line.Append("; T01 ").Append(BottleSnapshot.PhaseName(second.Phase)).Append(' ').Append(second.AttemptId).Append(' ').Append(second.Lesson.Puzzle.State.Encode(SecondPotion.Capacity))
                .Append(", selected ").Append(second.Lesson.Puzzle.Selected.ToString(CultureInfo.InvariantCulture));
            if (second.Completed)
            {
                line.Append(", t01_completed");
            }

            if (second.LoadFailed)
            {
                line.Append(", E1");
            }

            if (second.SaveFailed)
            {
                line.Append(", SAVE FAILED");
            }

            line.Append("; T02 ").Append(CauldronSnapshot.PhaseName(third.Phase)).Append(' ').Append(third.AttemptId).Append(' ').Append(third.Lesson.Puzzle.State.Encode(ThirdPotion.Capacity))
                .Append(", selected ").Append(third.Lesson.Puzzle.Selected.ToString(CultureInfo.InvariantCulture));
            if (third.RecipeSeen)
            {
                line.Append(", recipe_seen");
            }

            if (third.Completed)
            {
                line.Append(", t02_completed");
            }

            if (third.LoadFailed)
            {
                line.Append(", E1");
            }

            if (third.SaveFailed)
            {
                line.Append(", SAVE FAILED");
            }

            _orders.DescribeOrder(line);
            _shopView?.Describe(line);
            return line.ToString();
        }

        private string Buttons(VisualElement board)
        {
            float pixels = Screen.width / Mathf.Max(1f, _root.worldBound.width);
            var line = new StringBuilder();
            board.Query<Button>().ForEach(b =>
            {
                Rect r = b.worldBound;
                if (b.resolvedStyle.display == DisplayStyle.None || float.IsNaN(r.width) || r.width < 1f)
                {
                    return;
                }

                line.Append(' ').Append(b.name).Append('=').Append(Mathf.RoundToInt(r.center.x * pixels)).Append(',').Append(Mathf.RoundToInt(r.center.y * pixels))
                    .Append(" (").Append(Mathf.RoundToInt(r.width * pixels)).Append('x').Append(Mathf.RoundToInt(r.height * pixels)).Append(')');
            });
            return line.ToString();
        }

        private static bool IsNarrow(float safeShare)
        {
            return Application.isMobilePlatform && Screen.dpi > 0f && Screen.width * safeShare / (Screen.dpi / DensityBase) < NarrowBelowDp;
        }

        private static void SetInteractive(VisualElement board, bool interactive)
        {
            board.Query<Button>().ForEach(b => b.pickingMode = interactive ? PickingMode.Position : PickingMode.Ignore);
        }

        private void Paint(string className, string art)
        {
            Sprite sprite = _content.Sprite(art);
            _host.Query<VisualElement>(className: className).ForEach(e => e.style.backgroundImage = new StyleBackground(sprite));
        }

        internal void SetLabel(string name, string text)
        {
            _root.Q<Label>(name).text = text;
        }

        private const int LessonCount = 3;

        internal sealed class Field
        {
            public string Name { get; set; }

            public ILessonHost Host { get; set; }

            public VisualElement Board { get; set; }

            public Label Step { get; set; }

            public Label Heading { get; set; }

            public VisualElement[] Chips { get; set; }

            public VisualElement[] Track { get; set; }

            public int Number { get; set; }

            public Label Progress { get; set; }

            public Label Words { get; set; }

            public VisualElement Hand { get; set; }

            public VisualElement Ring { get; set; }

            public int HandPlayed { get; set; }

            public int HandLogged { get; set; }

            public int RecipePlayed { get; set; }

            public int RecipeLogged { get; set; }

            public PotionLayoutSpec Spec { get; set; }

            public string[] Steps { get; set; }

            public string[] Helps { get; set; }

            public string Wrong { get; set; }

            public string ProgressKey { get; set; }

            public Sprite TargetPlate { get; set; }

            public Sprite SelectedPlate { get; set; }
        }
    }
}
