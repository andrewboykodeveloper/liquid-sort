using System.Globalization;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class RitualPresenter
    {
        private readonly PathPresenter _path;

        public RitualPresenter(PathPresenter path)
        {
            _path = path;
        }

        private const string PickedClass = "potion-ritual-picked";
        private const string OverBowlClass = "potion-ritual-over";

        private const float MouthX = 0.505f;
        private const float MouthY = 0.172f;
        private const float MouthHalfWidth = 0.31f;
        private const float MouthHalfHeight = 0.078f;
        private const float FireX = 0.5f;
        private const float FireY = 0.8f;

        private const float FireFoot = 0.875f;
        private const float FireTop = 0.715f;
        private const float FireWidth = 0.32f;

        private const float EmptyBrew = 0.86f;
        private const float PouredBrew = 0.88f;
        private const float BrewedBrew = 0.9f;

        private const float CarryAbove = 20f;
        private const float DragStart = 8f;

        private const float FlyTime = 0.45f;
        private const float PourTime = 0.7f;
        private const float FadeTime = 0.25f;
        private const float ShortStreamTime = 0.35f;
        private const float PourTilt = 115f;
        private const float LipReach = 120f;
        private const float LipOver = 70f;
        private const float ReturnTime = 0.15f;

        private const float BoilTime = 1.2f;
        private const float FlareTime = 0.35f;
        private const float RiseTime = 1.1f;
        private const float RevealHold = 1.9f;
        private const float ShortBoil = 0.3f;
        private const float ShortFlare = 0.1f;
        private const float ShortRise = 0.35f;
        private const float ShortHold = 0.8f;

        private const float RitualHandIn = 0.15f;
        private const float RitualHandMove = 0.9f;
        private const float RitualHandOut = 0.25f;

        private const int BrewColor = 8;

        private static readonly string[] RitualVials = { UiNames.PotionRitualVial0, UiNames.PotionRitualVial1, UiNames.PotionRitualVial2 };
        private static readonly string[] RitualChecks = { UiNames.PotionRitualCheck0, UiNames.PotionRitualCheck1, UiNames.PotionRitualCheck2 };
        private static readonly string[] RitualMarks = { UiNames.PotionRitualCheck0Mark, UiNames.PotionRitualCheck1Mark, UiNames.PotionRitualCheck2Mark };
        private static readonly string[] RitualLabels = { UiNames.PotionRitualLabel0, UiNames.PotionRitualLabel1, UiNames.PotionRitualLabel2 };

        private readonly object _bowlOwner = new object();

        internal Button _bowl;
        internal Button[] _vials;
        private VisualElement[] _checks;
        internal VisualElement _ritualStage;
        private VisualElement _ritualShelf;
        internal VisualElement _ritualTip;
        private VisualElement _ritualHead;
        private VisualElement _brew;
        internal VisualElement _dim;
        private VisualElement _light;
        private VisualElement _glow;
        internal VisualElement _final;
        private VisualElement _line;
        private VisualElement _drop;
        private VisualElement _stream;
        private VisualElement _revealTitle;
        private VisualElement _revealTag;
        internal VisualElement _ritualHand;
        internal VisualElement _ritualRing;
        private VisualElement _fireGlow;
        private Flames _flames;
        private VisualElement _brewGlow;
        private VisualElement _flash;
        private VisualElement _ritualSlant;
        private Wreath _ritualCircle;
        private Motes _fireEmbers;
        private Motes _steam;
        internal Motes _bubbles;
        internal Motes _smoke;
        internal Motes _ritualGlints;
        internal Motes _ritualSparks;
        private int _holdProbe = -1;

        internal Rect _ritualLaid;
        internal Vector2 _mouth;
        internal Vector2 _mouthHalf;
        private Vector2 _fire;

        internal Color _brewColor;
        private Color _brewTarget;
        private float _brewLevel;
        private float _brewLevelTarget;
        private float _ritualClock;
        internal float _heat;
        private bool _brewSet;

        internal int _picked = -1;
        internal int _dragIndex = -1;
        internal int _dragPointer = -1;
        private Vector2 _dragStart;
        private bool _dragMoved;
        private bool _dragOver;
        private bool _suppressClick;
        private Vector2 _lineFrom;
        private Vector2 _lineTo;
        internal int _streaming = -1;
        private float _streamTime;
        private Vector2 _streamFrom;
        private Vector2 _streamSpot;
        private int _streamFromIndex = -1;
        private bool _splashed;
        private int _returning = -1;
        private Vector2 _returnFrom;
        private float _returnTime;
        private float _revealTime = -1f;
        private bool _flared;
        private float _ritualHandTime = -1f;
        private bool _ritualHandDone;
        private string _ritualShown;

        public void BowlTap()
        {
            if (!RitualTakes() || _picked < 0)
            {
                return;
            }

            int index = _picked;
            Unpick();
            PourIntoBowl(index, "a tap");
        }

        public void VialTap(int index)
        {
            if (_suppressClick)
            {
                _suppressClick = false;
                return;
            }

            PotionOrder order = _path._course.Order;
            if (!RitualTakes() || !order.IsDone(index) || order.IsPoured(index))
            {
                return;
            }

            StopRitualHand();
            if (_picked == index)
            {
                Unpick();
                _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " put back");
                return;
            }

            _picked = index;
            _path._audio.Play(Sounds.Lift);
            _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " taken");
        }

        internal void InitRitual(VisualElement root)
        {
            _bowl = root.Q<Button>(UiNames.PotionRitualBowl);
            _checks = OrderPresenter.Query(root, RitualChecks);
            _ritualStage = root.Q(UiNames.PotionRitualStage);
            _ritualShelf = _path._orders._ritualBoard.Q(className: "ov-shelf");
            _ritualTip = root.Q(UiNames.PotionRitualTip);
            _ritualHead = root.Q(UiNames.PotionRitualHead);
            _brew = root.Q(UiNames.PotionRitualBrew);
            _dim = root.Q(UiNames.PotionRitualDim);
            _light = root.Q(UiNames.PotionRitualLight);
            _glow = root.Q(UiNames.PotionRitualGlow);
            _final = root.Q(UiNames.PotionRitualFinal);
            _line = root.Q(UiNames.PotionRitualLine);
            _drop = root.Q(UiNames.PotionRitualDrop);
            _stream = root.Q(UiNames.PotionRitualStream);
            _revealTitle = root.Q(UiNames.PotionRitualRevealTitle);
            _revealTag = root.Q(UiNames.PotionRitualRevealTag);
            _ritualHand = root.Q(UiNames.PotionRitualHand);
            _ritualRing = root.Q(UiNames.PotionRitualRing);
            OrderPresenter.Picture(_bowl, _path._orders._cauldronArt);
            _light.style.backgroundImage = new StyleBackground(_path._orders._raysTexture);
            _glow.style.backgroundImage = new StyleBackground(_path._orders._dotTexture);
            _glow.style.unityBackgroundImageTintColor = OrderPresenter.Candle;

            root.Q(UiNames.PotionRitualFxBack).Add(OrderPresenter.ShadeLayer());
            VisualElement back = root.Q(UiNames.PotionRitualStageBack);
            VisualElement front = root.Q(UiNames.PotionRitualStageFront);
            _fireGlow = OrderFx.Glow(_path._orders._dotTexture);
            back.Add(_fireGlow);
            _ritualCircle = OrderPresenter.Circle(back, 5, out _ritualSlant);
            _flames = new Flames(front, _path._made.Keep(OrderFx.Flame()), _path._orders._dotTexture, _path._content.Sprite(ArtKeys.RitualCauldronHeat), _path._content.Sprite(ArtKeys.RitualCauldronCover));
            _brewGlow = OrderFx.Glow(_path._orders._dotTexture);
            front.Add(_brewGlow);
            _flash = OrderFx.Glow(_path._orders._dotTexture);
            front.Add(_flash);

            VisualElement fx = root.Q(UiNames.PotionRitualFx);
            _steam = new Motes(_path._orders._dotTexture, 51, 120);
            _smoke = new Motes(_path._orders._dotTexture, 52, 360);
            _fireEmbers = new Motes(_path._orders._emberTexture, 53, 200);
            _bubbles = new Motes(_path._orders._bubbleTexture, 54, 120);
            _ritualSparks = new Motes(_path._orders._emberTexture, 55, 260);
            _ritualGlints = new Motes(_path._orders._glintTexture, 56, 60);
            fx.Add(_steam);
            fx.Add(_smoke);
            fx.Add(_fireEmbers);
            fx.Add(_bubbles);
            fx.Add(_ritualSparks);
            fx.Add(_ritualGlints);

            _vials = new Button[RitualVials.Length];
            for (int i = 0; i < RitualVials.Length; i++)
            {
                int index = i;
                Button vial = root.Q<Button>(RitualVials[i]);
                _vials[i] = vial;
                vial.RegisterCallback<PointerDownEvent>(e => VialDown(index, e), TrickleDown.TrickleDown);
                vial.RegisterCallback<PointerMoveEvent>(e => VialMove(index, e), TrickleDown.TrickleDown);
                vial.RegisterCallback<PointerUpEvent>(e => VialUp(index, e), TrickleDown.TrickleDown);
                vial.RegisterCallback<PointerCancelEvent>(e => VialCancel(index, e.pointerId), TrickleDown.TrickleDown);
                vial.RegisterCallback<PointerCaptureOutEvent>(e => VialCancel(index, e.pointerId));
                VisualElement check = _checks[i];
                Label mark = root.Q<Label>(RitualMarks[i]);
                check.generateVisualContent += context => DrawCheck(context, check, mark);
            }

            _line.generateVisualContent += DrawRitualLine;
            _path._spell.InitSpell(root);
            _holdProbe = AppStart.RitualHold;
        }

        internal void BindRitual(Palette palette)
        {
            _brewColor = palette.LiquidOf(BrewColor);
            _brewTarget = _brewColor;
        }

        internal void DropOrderGesture()
        {
            DropCarried();
            if (_returning >= 0)
            {
                SetVial(_returning, Vector2.zero, 0f);
                _returning = -1;
            }

            Unpick();
            StopRitualHand();
            _path._spell.DropSpellFinger();
        }

        internal void DropCarried()
        {
            if (_dragIndex < 0)
            {
                return;
            }

            Button vial = _vials[_dragIndex];
            if (_dragPointer >= 0 && vial.HasPointerCapture(_dragPointer))
            {
                vial.ReleasePointer(_dragPointer);
            }

            SetVial(_dragIndex, Vector2.zero, 0f);
            _path.Log("flask " + _dragIndex.ToString(CultureInfo.InvariantCulture) + " back on the shelf");
            _dragIndex = -1;
            _dragPointer = -1;
            _dragMoved = false;
            _suppressClick = true;
            _line.MarkDirtyRepaint();
        }

        internal void PrepareRitual()
        {
            _dragIndex = -1;
            _dragPointer = -1;
            _dragMoved = false;
            _dragOver = false;
            _returning = -1;
            _streamFromIndex = -1;
            _picked = -1;
            _revealTime = -1f;
            _ritualShown = null;
            _ritualLaid = default;
            _ritualClock = 0f;
            _heat = 0f;
            for (int i = 0; i < _vials.Length; i++)
            {
                SetVial(i, Vector2.zero, 0f);
                _vials[i].style.opacity = 1f;
            }

            ResetReveal();
            _path._spell.PrepareSpell();
            _drop.AddToClassList(ScreenHost.HiddenClass);
            _line.AddToClassList(ScreenHost.HiddenClass);
            _stream.AddToClassList(ScreenHost.HiddenClass);
            StopRitualHand();
            foreach (Motes motes in new[] { _steam, _smoke, _fireEmbers, _bubbles, _ritualSparks, _ritualGlints })
            {
                motes.Clear();
            }

            _brewSet = false;
        }

        private void SetBrew()
        {
            _brewSet = true;
            _brewTarget = BrewOf(-1);
            _brewColor = _brewTarget;
            _brewLevelTarget = _path._course.Order.PouredShown > 0 ? PouredBrew : EmptyBrew;
            _brewLevel = _brewLevelTarget;
        }

        private void ResetReveal()
        {
            _dim.style.opacity = 0f;
            _light.AddToClassList(ScreenHost.HiddenClass);
            _glow.AddToClassList(ScreenHost.HiddenClass);
            _final.AddToClassList(ScreenHost.HiddenClass);
            _revealTitle.AddToClassList(ScreenHost.HiddenClass);
            _revealTag.AddToClassList(ScreenHost.HiddenClass);
            _flash.style.opacity = 0f;
            _ritualTip.style.opacity = 1f;
            _ritualShelf.style.opacity = 1f;
            _ritualHead.style.opacity = 1f;
            _flared = false;
        }

        private bool RitualTakes()
        {
            PotionOrder order = _path._course.Order;
            return _path._face == PathPresenter.Face.OrderRitual && !_path._changing && !_path._orders._pauseShown && order.Phase == OrderPhase.Ritual && order.PendingPour < 0 && !order.SaveFailed && _streaming < 0;
        }

        internal void TickRitual(float dt)
        {
            PotionOrder order = _path._course.Order;
            _ritualClock += dt;

            if (_path._boardOwner != _bowlOwner)
            {
                _path._board.Clear();
                _path._boardOwner = _bowlOwner;
                _path._boardPourShown = null;
                _path._boardAttempt = -1;
                _path._layout = null;
                _path._placedBound = default;
            }

            LayRitual();

            int toDraw = order.PourToDraw;
            if (toDraw >= 0 && _streaming < 0 && !_path._changing && _ritualLaid.width > 1f)
            {
                StartStream(toDraw);
            }

            TickStream(dt);
            TickReturn(dt);
            TickReveal(dt);
            _path._spell.TickSpell(dt);
            TickCauldron(dt);
            if (_holdProbe >= 0 && (_dragIndex < 0 || _dragIndex == _holdProbe) && RitualTakes() && order.IsDone(_holdProbe) && !order.IsPoured(_holdProbe) && _ritualLaid.width > 1f)
            {
                if (_dragIndex < 0)
                {
                    _path.Log("flask " + _holdProbe.ToString(CultureInfo.InvariantCulture) + " held for the check");
                }

                _dragIndex = _holdProbe;
                _dragMoved = true;
                StopRitualHand();
                DrawDrag(_mouth + new Vector2(-150f, -160f), true);
            }

            for (int i = 0; i < _vials.Length; i++)
            {
                bool flying = _streaming == i && !_path._game.Preferences.ShortMotion;
                _vials[i].EnableInClassList(ScreenHost.HiddenClass, !order.IsDone(i) || (order.IsPoured(i) && !flying));
                _vials[i].EnableInClassList(PickedClass, _picked == i);
                _checks[i].EnableInClassList(ScreenHost.HiddenClass, !order.ShowsPoured(i));
            }

            bool carrying = _dragIndex >= 0 && _dragMoved;
            _drop.EnableInClassList(ScreenHost.HiddenClass, (!carrying && _picked < 0) || order.RevealReady);
            _drop.EnableInClassList(OverBowlClass, carrying && _dragOver);
            _line.EnableInClassList(ScreenHost.HiddenClass, !carrying);
            _ritualShelf.EnableInClassList(ScreenHost.HiddenClass, order.PouredShown >= PotionOrder.BatchCount && !order.RevealReady);

            Localization text = _path._ui.Text;
            int shown = order.PouredShown;
            string title = order.RevealReady && !_path._spell._revealFromSpell && _revealTime < BoilOf() ? TextKeys.OrderBowlWarm : TextKeys.OrderRitualTitle;
            string words = shown >= PotionOrder.BatchCount ? TextKeys.OrderRitualReady : TextKeys.OrderRitualPrompt;
            string key = title + "/" + words + "/" + shown.ToString(CultureInfo.InvariantCulture);
            if (key != _ritualShown)
            {
                _ritualShown = key;
                _path.SetLabel(UiNames.PotionRitualTitle, text.Get(title));
                _path.SetLabel(UiNames.PotionRitualWords, text.Get(words));
                _path.SetLabel(UiNames.PotionRitualCount, text.Format(TextKeys.OrderInBowl, shown, PotionOrder.BatchCount));
            }

            TickRitualHand(dt);
            foreach (Motes motes in new[] { _steam, _smoke, _fireEmbers, _bubbles, _ritualSparks, _ritualGlints })
            {
                motes.Tick(dt);
            }
        }

        private Rect CauldronPicture(VisualElement space)
        {
            Rect box = _bowl.ChangeCoordinatesTo(space, _bowl.contentRect);
            if (_path._orders._cauldronArt == null || box.width < 1f || box.height < 1f || float.IsNaN(box.width))
            {
                return box;
            }

            float aspect = _path._orders._cauldronArt.rect.width / _path._orders._cauldronArt.rect.height;
            if (box.width / box.height > aspect)
            {
                float width = box.height * aspect;
                return new Rect(box.center.x - width / 2f, box.y, width, box.height);
            }

            float height = box.width / aspect;
            return new Rect(box.x, box.center.y - height / 2f, box.width, height);
        }

        private void LayRitual()
        {
            Rect stage = _ritualStage.layout;
            if (float.IsNaN(stage.width) || stage.width < 1f || stage == _ritualLaid)
            {
                return;
            }

            Rect picture = CauldronPicture(_ritualStage);
            if (picture.width < 1f)
            {
                return;
            }

            _ritualLaid = stage;
            var mouth = new Vector2(picture.x + picture.width * MouthX, picture.y + picture.height * MouthY);
            var half = new Vector2(picture.width * MouthHalfWidth, picture.height * MouthHalfHeight);
            _brew.style.left = mouth.x - half.x;
            _brew.style.top = mouth.y - half.y;
            _brew.style.width = half.x * 2f;
            _brew.style.height = half.y * 2f;
            var fire = new Vector2(picture.x + picture.width * FireX, picture.y + picture.height * FireY);
            OrderFx.Center(_fireGlow, fire, picture.width * 0.95f, picture.height * 0.5f);
            float fireTop = picture.y + picture.height * FireTop;
            _flames.Place(picture, new Rect(fire.x - picture.width * FireWidth / 2f, fireTop, picture.width * FireWidth, picture.y + picture.height * FireFoot - fireTop));
            OrderPresenter.PlaceCircle(_ritualSlant, new Vector2(mouth.x, picture.yMax - picture.height * 0.03f), picture.width * 0.66f, 0.3f);
            OrderFx.Center(_brewGlow, mouth - new Vector2(0f, half.y * 3f), half.x * 3.4f, half.x * 2.4f);
            OrderFx.Center(_flash, mouth, half.x * 3f, half.x * 3f);
            _mouth = _ritualStage.ChangeCoordinatesTo(_path._orders._ritualBoard, mouth);
            _fire = _ritualStage.ChangeCoordinatesTo(_path._orders._ritualBoard, fire);
            _mouthHalf = half;
            OrderFx.Center(_drop, _mouth, half.x * 2f + 70f, half.y * 2f + 70f);
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "PathPresenter: the cauldron's mouth at {0:F0},{1:F0} points, {2:F0}x{3:F0}", _mouth.x, _mouth.y, half.x * 2f, half.y * 2f));
        }

        private void TickCauldron(float dt)
        {
            if (_ritualLaid.width < 1f || _path._palette == null)
            {
                return;
            }

            if (!_brewSet)
            {
                SetBrew();
            }

            PotionOrder order = _path._course.Order;
            bool shortMotion = _path._game.Preferences.ShortMotion;
            int poured = order.PouredShown;
            float flicker = 0.78f + 0.13f * Mathf.Sin(_ritualClock * 11f) + 0.09f * Mathf.Sin(_ritualClock * 23.7f);
            _fireGlow.style.unityBackgroundImageTintColor = OrderPresenter.Ember;
            _fireGlow.style.opacity = Mathf.Clamp01((0.62f + 0.38f * _heat) * (shortMotion ? 0.9f : flicker));

            float drive = order.Spell != null ? order.Spell.Drive : 0f;
            _flames.Tick(shortMotion ? 0f : dt, 0.75f + 0.35f * _heat + 0.6f * drive);
            _ritualCircle.Color = OrderPresenter.RuneAmber;
            _ritualCircle.style.opacity = Mathf.Clamp01(0.32f + 0.18f * poured + 0.6f * _heat);
            OrderPresenter.Turn(_ritualCircle, _ritualClock * (5f + 70f * _heat));

            float k = 1f - Mathf.Exp(-dt * 3.5f);
            _brewColor = Color.Lerp(_brewColor, _brewTarget, k);
            _brewLevel = Mathf.Lerp(_brewLevel, _brewLevelTarget, k);
            _brew.style.backgroundColor = _brewColor;
            _brew.style.opacity = _brewLevel;
            _brewGlow.style.unityBackgroundImageTintColor = _brewColor;
            _brewGlow.style.opacity = Mathf.Clamp01(0.08f * poured + 0.5f * _heat);
            if (shortMotion)
            {
                return;
            }

            if (_fireEmbers.Next(0f, 1f) < dt * (9f + 30f * _heat))
            {
                Vector2 from = _fire + new Vector2(_fireEmbers.Next(-90f, 90f), _fireEmbers.Next(-20f, 20f));
                _fireEmbers.Emit(from, new Vector2(_fireEmbers.Next(-40f, 40f), _fireEmbers.Next(-260f, -140f)), _fireEmbers.Next(0.9f, 1.7f), _fireEmbers.Next(10f, 24f), OrderPresenter.Ember, 0.4f, 0f, 18f, true);
            }

            if (_steam.Next(0f, 1f) < dt * 5f)
            {
                Vector2 from = _mouth + new Vector2(_steam.Next(-_mouthHalf.x * 0.7f, _mouthHalf.x * 0.7f), -_mouthHalf.y);
                _steam.Emit(from, new Vector2(_steam.Next(-18f, 18f), _steam.Next(-110f, -70f)), _steam.Next(1.8f, 2.8f), _steam.Next(60f, 100f), new Color(1f, 1f, 1f, 0.16f), 0.2f, 0f, 26f, false, 2.6f);
            }

            if (_bubbles.Next(0f, 1f) < dt * (1.5f + 2.5f * poured + 14f * _heat))
            {
                Vector2 from = _mouth + new Vector2(_bubbles.Next(-_mouthHalf.x * 0.75f, _mouthHalf.x * 0.75f), _bubbles.Next(-_mouthHalf.y * 0.5f, _mouthHalf.y * 0.5f));
                var light = Color.Lerp(_brewColor, Color.white, 0.55f);
                _bubbles.Emit(from, new Vector2(0f, _bubbles.Next(-40f, -14f)), _bubbles.Next(0.35f, 0.8f), _bubbles.Next(16f, 34f), light, 0f, 0f, 0f, false, 1.3f);
            }
        }

        private Color BrewOf(int streaming)
        {
            PotionOrder order = _path._course.Order;
            var sum = new Color(0f, 0f, 0f, 0f);
            int count = 0;
            for (int i = 0; i < PotionOrder.BatchCount; i++)
            {
                if (order.ShowsPoured(i) || i == streaming)
                {
                    sum += _path._palette.LiquidOf(_path._course.Order.Card.Brews[i].Essence);
                    count++;
                }
            }

            return count == 0 ? new Color(0.09f, 0.08f, 0.07f, 1f) : sum / count;
        }

        private void TickStream(float dt)
        {
            if (_streaming < 0)
            {
                _stream.AddToClassList(ScreenHost.HiddenClass);
                return;
            }

            _streamTime += dt;
            int index = _streaming;
            bool shortMotion = _path._game.Preferences.ShortMotion;
            float whole = shortMotion ? ShortStreamTime : FlyTime + PourTime + FadeTime;
            Vector2 lip = _mouth - new Vector2(0f, LipOver);
            Color color = _path._palette.LiquidOf(_path._course.Order.Card.Brews[index].Essence);
            bool pouring;
            if (shortMotion)
            {
                pouring = true;
            }
            else
            {
                float fly = OrderFx.Smooth(_streamTime / FlyTime);
                float tilt = PourTilt * fly;
                float radians = tilt * Mathf.Deg2Rad;
                _streamSpot = lip - new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians)) * LipReach;
                var at = Vector2.Lerp(_streamFrom, _streamSpot, fly);
                SetVial(index, at - VialHome(index), tilt);
                pouring = _streamTime >= FlyTime && _streamTime < FlyTime + PourTime;
                _vials[index].style.opacity = 1f - Mathf.Clamp01((_streamTime - FlyTime - PourTime) / FadeTime);
            }

            _stream.EnableInClassList(ScreenHost.HiddenClass, !pouring);
            if (pouring)
            {
                float t = shortMotion ? _streamTime / whole : (_streamTime - FlyTime) / PourTime;
                float width = 30f * (shortMotion ? 1f : 0.55f + 0.45f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)));
                _stream.style.left = lip.x - width / 2f;
                _stream.style.top = lip.y;
                _stream.style.width = width;
                _stream.style.height = _mouth.y - lip.y + 8f;
                _stream.style.backgroundColor = color;
                _brewTarget = BrewOf(index);
                _brewLevelTarget = PouredBrew;
                if (!_splashed)
                {
                    _splashed = true;
                    _path._audio.Play(Sounds.Pour);
                    if (!shortMotion)
                    {
                        _ritualSparks.Burst(_mouth, 40, 140f, 460f, 0.4f, 0.8f, 12f, 30f, Color.Lerp(color, Color.white, 0.3f), 2.4f, -520f, -90f, 140f);
                        _ritualGlints.Burst(_mouth, 5, 80f, 300f, 0.35f, 0.7f, 50f, 90f, Color.white, 2.5f);
                    }
                }

                if (!shortMotion && _ritualSparks.Next(0f, 1f) < dt * 26f)
                {
                    Vector2 at = _mouth + new Vector2(_ritualSparks.Next(-26f, 26f), 0f);
                    _ritualSparks.Emit(at, new Vector2(_ritualSparks.Next(-120f, 120f), _ritualSparks.Next(-260f, -120f)), _ritualSparks.Next(0.25f, 0.5f), _ritualSparks.Next(10f, 20f), Color.Lerp(color, Color.white, 0.4f), 1f, -700f);
                }
            }

            if (_streamTime < whole)
            {
                return;
            }

            _streaming = -1;
            _stream.AddToClassList(ScreenHost.HiddenClass);
            if (!shortMotion)
            {
                _ritualGlints.Burst(_streamSpot, 8, 60f, 220f, 0.4f, 0.8f, 40f, 80f, OrderPresenter.Gold, 2.5f);
            }

            SetVial(index, Vector2.zero, 0f);
            _vials[index].style.opacity = 1f;
            _path._course.Order.PourInShown();
            _path._audio.Play(Sounds.Mix);
            _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " shown in the cauldron");
        }

        private void TickReturn(float dt)
        {
            if (_returning < 0)
            {
                return;
            }

            _returnTime += dt;
            float t = _path._game.Preferences.ShortMotion ? 1f : Mathf.Clamp01(_returnTime / ReturnTime);
            float eased = 1f - (1f - t) * (1f - t);
            SetVial(_returning, Vector2.Lerp(_returnFrom, Vector2.zero, eased), 0f);
            if (t >= 1f)
            {
                _returning = -1;
            }
        }

        private void TickReveal(float dt)
        {
            PotionOrder order = _path._course.Order;
            if (!order.RevealReady)
            {
                if (_revealTime >= 0f)
                {
                    ResetReveal();
                }

                _revealTime = -1f;
                _heat = Mathf.Max(0f, _heat - dt * 2f);
                return;
            }

            if (_revealTime < 0f)
            {
                _revealTime = _path._spell._revealFromSpell ? BoilOf() : 0f;
                _path._spell._revealFromSpell = false;
                ResetReveal();
                StopRitualHand();
                Unpick();
                _path._audio.Play(Sounds.Mix);
                _path.Log(order.Replaying ? "the magic plays again" : "the magic plays");
            }
            else
            {
                _revealTime += dt;
            }

            bool shortMotion = _path._game.Preferences.ShortMotion;
            float boil = BoilOf();
            float flare = shortMotion ? ShortFlare : FlareTime;
            float rise = shortMotion ? ShortRise : RiseTime;
            float hold = shortMotion ? ShortHold : RevealHold;
            float t = _revealTime;
            _heat = Mathf.Clamp01(t / boil);
            _dim.style.opacity = 0.5f * Mathf.Clamp01(t / 0.4f);
            float away = 1f - Mathf.Clamp01(t / 0.3f);
            _ritualTip.style.opacity = away;
            _ritualShelf.style.opacity = away;

            if (!shortMotion && t < boil + flare)
            {
                for (int e = 0; e < PotionOrder.BatchCount; e++)
                {
                    float angle = t * 5.5f + e * 2.094f;
                    Color color = _path._palette.LiquidOf(_path._course.Order.Card.Brews[e].Essence);
                    color.a = 0.5f;
                    Vector2 from = _mouth + new Vector2(Mathf.Cos(angle) * _mouthHalf.x * 0.55f, -_mouthHalf.y);
                    float up = 230f + 160f * _heat;
                    _smoke.Emit(from, new Vector2(-Mathf.Sin(angle) * 70f, -up), _smoke.Next(1.2f, 1.8f), _smoke.Next(56f, 90f), color, 0.5f, 0f, 0f, false, 2.4f);
                }
            }

            if (t >= boil && !_flared)
            {
                _flared = true;
                _brewTarget = Color.Lerp(_path._palette.LiquidOf(BrewColor), OrderPresenter.Candle, 0.25f);
                _brewLevelTarget = BrewedBrew;
                _path._audio.Play(Sounds.Helper);
                if (!shortMotion)
                {
                    _ritualSparks.Burst(_mouth, 110, 260f, 980f, 0.6f, 1.4f, 14f, 34f, OrderPresenter.Gold, 1.6f, 260f);
                    for (int e = 0; e < PotionOrder.BatchCount; e++)
                    {
                        _ritualSparks.Burst(_mouth, 30, 200f, 760f, 0.5f, 1.2f, 12f, 28f, Color.Lerp(_path._palette.LiquidOf(_path._course.Order.Card.Brews[e].Essence), Color.white, 0.25f), 1.8f, 200f);
                    }
                    _ritualGlints.Burst(_mouth, 10, 200f, 520f, 0.5f, 0.9f, 50f, 90f, Color.white, 2f);
                }
            }

            if (t >= boil)
            {
                float f = (t - boil) / (flare + 0.45f);
                _flash.style.unityBackgroundImageTintColor = OrderPresenter.Gold;
                _flash.style.opacity = 1f - Mathf.Clamp01(f);
                _flash.style.scale = new Scale(Vector3.one * Mathf.Lerp(0.4f, 3.2f, OrderFx.EaseOut(f)));
            }

            float r = Mathf.Clamp01((t - boil - flare * 0.5f) / rise);
            if (r > 0f)
            {
                float eased = OrderFx.EaseOut(r);
                float top = 400f;
                float bottom = _mouth.y - 50f;
                float height = Mathf.Clamp(bottom - top, 380f, 620f);
                float aspect = _path._orders._orderBrew != null ? _path._orders._orderBrew.rect.width / _path._orders._orderBrew.rect.height : 0.75f;
                var rest = new Vector2(540f, top + height / 2f);
                float scale = shortMotion ? 1f : Mathf.Lerp(0.25f, 1f, eased);
                Vector2 middle = shortMotion ? rest : Vector2.Lerp(_mouth, rest, eased);
                _final.RemoveFromClassList(ScreenHost.HiddenClass);
                OrderFx.Center(_final, middle, height * aspect * scale, height * scale);
                _final.style.opacity = Mathf.Clamp01(r * 3f);
                _light.RemoveFromClassList(ScreenHost.HiddenClass);
                float rays = Mathf.Min(height * 1.7f, 760f) * scale;
                OrderFx.Center(_light, middle, rays, rays);
                _light.style.unityBackgroundImageTintColor = OrderPresenter.Gold;
                _light.style.opacity = 0.75f * Mathf.Clamp01(r * 2f);
                OrderPresenter.Turn(_light, t * 14f);
                _glow.RemoveFromClassList(ScreenHost.HiddenClass);
                OrderFx.Center(_glow, middle, height * 1.5f * scale, height * 1.5f * scale);
                _glow.style.opacity = 0.85f * Mathf.Clamp01(r * 2f) * (0.85f + 0.15f * Mathf.Sin(t * 3f));
                float words = Mathf.Clamp01((r - 0.35f) / 0.4f);
                _revealTitle.EnableInClassList(ScreenHost.HiddenClass, words <= 0f);
                _revealTag.EnableInClassList(ScreenHost.HiddenClass, words <= 0f);
                _revealTitle.style.opacity = words;
                _revealTag.style.opacity = words;
                _ritualHead.style.opacity = 1f - words;
                if (!shortMotion && r >= 1f && _ritualGlints.Next(0f, 1f) < dt * 5f)
                {
                    Vector2 at = middle + new Vector2(_ritualGlints.Next(-height * aspect * 0.35f, height * aspect * 0.35f), _ritualGlints.Next(-height * 0.4f, height * 0.35f));
                    _ritualGlints.Emit(at, Vector2.zero, _ritualGlints.Next(0.45f, 0.8f), _ritualGlints.Next(50f, 96f), Color.white);
                }

                if (!shortMotion && _ritualSparks.Next(0f, 1f) < dt * 14f)
                {
                    Vector2 at = middle + new Vector2(_ritualSparks.Next(-height * 0.6f, height * 0.6f), _ritualSparks.Next(-height * 0.5f, height * 0.2f));
                    _ritualSparks.Emit(at, new Vector2(_ritualSparks.Next(-20f, 20f), _ritualSparks.Next(-60f, -20f)), _ritualSparks.Next(1f, 1.8f), _ritualSparks.Next(10f, 22f), OrderPresenter.Gold, 0.3f, 0f, 12f, true);
                }
            }

            if (t >= boil + flare + rise + hold)
            {
                order.RevealShown();
                _path.Log("the magic is shown");
            }
        }

        private float BoilOf()
        {
            return _path._game.Preferences.ShortMotion ? ShortBoil : BoilTime;
        }

        private void TickRitualHand(float dt)
        {
            PotionOrder order = _path._course.Order;
            if (!_ritualHandDone && _path._hand != null && _holdProbe < 0 && RitualTakes() && order.PouredShown == 0 && _picked < 0 && _dragIndex < 0 && _ritualLaid.width > 1f)
            {
                _ritualHandDone = true;
                _ritualHandTime = 0f;
                _path.Log("hand on the first flask");
            }

            if (_ritualHandTime < 0f)
            {
                return;
            }

            _ritualHandTime += dt;
            bool shortMotion = _path._game.Preferences.ShortMotion;
            float whole = shortMotion ? PathPresenter.HandStill : RitualHandIn + RitualHandMove + RitualHandOut;
            if (_ritualHandTime >= whole || !RitualTakes())
            {
                StopRitualHand();
                return;
            }

            Vector2 from = VialHome(0) + new Vector2(0f, 10f * PathPresenter.PointsPerUnit);
            Vector2 to = _mouth;
            float opacity;
            float travel;
            if (shortMotion)
            {
                opacity = 1f;
                travel = 0f;
            }
            else if (_ritualHandTime < RitualHandIn)
            {
                opacity = _ritualHandTime / RitualHandIn;
                travel = 0f;
            }
            else if (_ritualHandTime < RitualHandIn + RitualHandMove)
            {
                opacity = 1f;
                travel = OrderFx.Smooth((_ritualHandTime - RitualHandIn) / RitualHandMove);
            }
            else
            {
                opacity = 1f - (_ritualHandTime - RitualHandIn - RitualHandMove) / RitualHandOut;
                travel = 1f;
            }

            var tip = Vector2.Lerp(from, to, travel);
            float height = PathPresenter.HandHeight * PathPresenter.PointsPerUnit;
            float width = height * _path._hand.rect.width / _path._hand.rect.height;
            _ritualHand.RemoveFromClassList(ScreenHost.HiddenClass);
            _ritualHand.style.left = tip.x - _path._handPivot.x * width;
            _ritualHand.style.top = tip.y - _path._handPivot.y * height;
            _ritualHand.style.opacity = opacity;
            float ring = shortMotion || travel <= 0f ? 1f - 0.6f * Mathf.Clamp01(_ritualHandTime / whole) : 0f;
            _ritualRing.EnableInClassList(ScreenHost.HiddenClass, ring <= 0f);
            if (ring > 0f)
            {
                float size = PathPresenter.RingSize * PathPresenter.PointsPerUnit;
                _ritualRing.style.left = from.x - size / 2f;
                _ritualRing.style.top = from.y - size / 2f;
                _ritualRing.style.width = size;
                _ritualRing.style.height = size;
                _ritualRing.style.opacity = Mathf.Min(opacity, ring);
            }
        }

        internal void StopRitualHand()
        {
            _ritualHandTime = -1f;
            _ritualHand.AddToClassList(ScreenHost.HiddenClass);
            _ritualRing.AddToClassList(ScreenHost.HiddenClass);
        }

        private void VialDown(int index, PointerDownEvent e)
        {
            _suppressClick = false;
            if (e.button != 0 || !RitualTakes() || _dragIndex >= 0 || !_path._course.Order.IsDone(index) || _path._course.Order.IsPoured(index))
            {
                return;
            }

            _dragIndex = index;
            _dragPointer = e.pointerId;
            _dragStart = e.position;
            _dragMoved = false;
            _dragOver = false;
            StopRitualHand();
        }

        private void VialMove(int index, PointerMoveEvent e)
        {
            if (_dragIndex != index || e.pointerId != _dragPointer)
            {
                return;
            }

            var position = (Vector2)e.position;
            if (!_dragMoved)
            {
                if ((position - _dragStart).magnitude < DragStart * _path._laidOutScale)
                {
                    return;
                }

                _dragMoved = true;
                Unpick();
                _path._audio.Play(Sounds.Lift);
                _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " carried");
            }

            DrawDrag(_path._orders._ritualBoard.WorldToLocal(position), _bowl.worldBound.Contains(position));
        }

        private void VialUp(int index, PointerUpEvent e)
        {
            if (_dragIndex != index || e.pointerId != _dragPointer)
            {
                return;
            }

            bool moved = _dragMoved;
            _dragIndex = -1;
            _dragPointer = -1;
            _dragMoved = false;
            _line.MarkDirtyRepaint();
            if (!moved)
            {
                return;
            }

            _suppressClick = true;
            var position = (Vector2)e.position;
            if (_bowl.worldBound.Contains(position) && PourIntoBowl(index, "a drag"))
            {
                return;
            }

            ReturnVial(index);
            _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " let go outside the cauldron");
        }

        private void VialCancel(int index, int pointerId)
        {
            if (_dragIndex != index || pointerId != _dragPointer)
            {
                return;
            }

            bool moved = _dragMoved;
            _dragIndex = -1;
            _dragPointer = -1;
            _dragMoved = false;
            _line.MarkDirtyRepaint();
            if (moved)
            {
                _suppressClick = true;
                ReturnVial(index);
                _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " carry cancelled");
            }
        }

        private void DrawDrag(Vector2 finger, bool over)
        {
            Vector2 at = finger - new Vector2(0f, CarryAbove * PathPresenter.PointsPerUnit);
            SetVial(_dragIndex, at - VialHome(_dragIndex), 0f);
            _dragOver = over;
            _lineFrom = at;
            _lineTo = _mouth;
            _line.MarkDirtyRepaint();
        }

        private void ReturnVial(int index)
        {
            if (_returning >= 0 && _returning != index)
            {
                SetVial(_returning, Vector2.zero, 0f);
            }

            _returning = index;
            _returnTime = 0f;
            Translate t = _vials[index].style.translate.value;
            _returnFrom = new Vector2(t.x.value, t.y.value);
        }

        private bool PourIntoBowl(int index, string how)
        {
            PotionOrder order = _path._course.Order;
            Vector2 from = VialHome(index) + VialOffset(index);
            if (!order.PourIn(index))
            {
                return false;
            }

            _returning = _returning == index ? -1 : _returning;
            _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " into the cauldron by " + how + (order.SaveFailed ? ", its save failed: " + order.SaveProblem : string.Empty));
            if (order.SaveFailed)
            {
                SetVial(index, Vector2.zero, 0f);
                return true;
            }

            _streamFrom = from;
            _streamFromIndex = index;
            StartStream(index);
            return true;
        }

        private void StartStream(int index)
        {
            _streaming = index;
            _streamTime = 0f;
            _splashed = false;
            if (_streamFromIndex != index)
            {
                _streamFrom = VialHome(index);
            }

            _streamFromIndex = -1;
            _path._audio.Play(Sounds.Lift);
            _path.Log("flask " + index.ToString(CultureInfo.InvariantCulture) + " pours into the cauldron");
        }

        internal void Unpick()
        {
            _picked = -1;
        }

        private Vector2 VialHome(int index)
        {
            Button vial = _vials[index];
            return vial.parent.ChangeCoordinatesTo(_path._orders._ritualBoard, vial.layout.center);
        }

        private Vector2 VialOffset(int index)
        {
            Translate t = _vials[index].style.translate.value;
            return new Vector2(t.x.value, t.y.value);
        }

        private void SetVial(int index, Vector2 offset, float tilt)
        {
            Button vial = _vials[index];
            vial.style.translate = new Translate(offset.x, offset.y);
            vial.style.rotate = new Rotate(new Angle(tilt, AngleUnit.Degree));
        }

        private void DrawRitualLine(MeshGenerationContext context)
        {
            if (_dragIndex < 0 || !_dragMoved || _path._palette == null)
            {
                return;
            }

            float length = Vector2.Distance(_lineFrom, _lineTo);
            if (length < 1f)
            {
                return;
            }

            Vector2 way = (_lineTo - _lineFrom) / length;
            Painter2D p = context.painter2D;
            Color gold = _path._palette.GuideTarget;
            p.strokeColor = new Color(gold.r, gold.g, gold.b, _dragOver ? 0.95f : 0.7f);
            p.lineWidth = 6f;
            p.lineCap = LineCap.Round;
            const float dash = 21f;
            const float gap = 15f;
            for (float d = 0f; d < length; d += dash + gap)
            {
                p.BeginPath();
                p.MoveTo(_lineFrom + way * d);
                p.LineTo(_lineFrom + way * Mathf.Min(d + dash, length));
                p.Stroke();
            }
        }

        private static void DrawCheck(MeshGenerationContext context, VisualElement check, Label mark)
        {
            float w = check.layout.width;
            float h = check.layout.height;
            if (float.IsNaN(w) || w < 1f)
            {
                return;
            }

            Painter2D p = context.painter2D;
            p.strokeColor = mark.resolvedStyle.color;
            p.lineWidth = w * 0.09f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(w * 0.3f, h * 0.52f));
            p.LineTo(new Vector2(w * 0.45f, h * 0.67f));
            p.LineTo(new Vector2(w * 0.72f, h * 0.36f));
            p.Stroke();
        }

        internal void ApplyRitualTexts()
        {
            Localization text = _path._ui.Text;
            _path.SetLabel(UiNames.PotionRitualGaugeLabel, text.Get(TextKeys.SpellGauge));
            _path._spell._spellWordsShown = null;
            _path.SetLabel(UiNames.PotionRitualRevealTitle, text.Get(_path._course.Order.Card.Ready));
            _path.SetLabel(UiNames.PotionRitualRevealWords, text.Get(TextKeys.OrderRevealTag));
            for (int i = 0; i < RitualLabels.Length; i++)
            {
                _path.SetLabel(RitualLabels[i], text.Get(_path._course.Order.Card.Brews[i].Name));
                _path.SetLabel(RitualMarks[i], string.Empty);
                _vials[i].tooltip = text.Get(_path._course.Order.Card.Brews[i].Name);
            }

            _ritualShown = null;
        }
    }
}
