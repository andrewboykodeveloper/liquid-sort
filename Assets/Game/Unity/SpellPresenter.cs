using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Core;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class SpellPresenter
    {
        private readonly PathPresenter _path;

        public SpellPresenter(PathPresenter path)
        {
            _path = path;
        }

        private const float SignsRowBottom = 492f;
        private const float SignHalfMost = 290f;

        private const float SpellFadeTime = 0.3f;
        private const float TrailLife = 0.35f;
        private const float SignFlashTime = 0.6f;
        private const float SignInTime = 0.4f;

        private const float SpellHandTrace = 2.2f;
        private const float SpellHandRest = 0.8f;
        private const float SpellIdle = 5f;
        private const float FinaleIdle = 3f;

        private const float BoilShake = 5f;
        private const float FinaleShake = 14f;
        private const float TapKick = 8f;
        private const float ShakeMost = 20f;
        private const float ShakeZoom = 1.05f;

        private const float BotWait = 0.4f;
        private const float BotPoint = 0.12f;
        private const float BotTap = 0.13f;

        private readonly List<Vector4> _trail = new List<Vector4>();
        private readonly System.Random _spellRandom = new System.Random(57);

        private VisualElement _spellTouch;
        private VisualElement _spellSign;
        private VisualElement _spellSigns;
        private VisualElement _spellTag;
        private Label _spellTitle;
        private VisualElement _gauge;
        private VisualElement _gaugeGlass;
        private VisualElement _gaugeGlow;

        private Spell _spellShown;
        private SpellPhase _spellPhase;
        private float _spellFade;
        private float _spellTime;
        private float _spellClock;
        private Sign[] _spellSignsOf = System.Array.Empty<Sign>();
        internal string _spellWordsShown;

        private Vector2 _signCenter;
        private float _signHalf;
        private Sign _signOut;
        private int _signOutColor;
        private float _signFlash;
        private float _signIn = 1f;

        private int _spellPointer = -1;
        private Vector2 _spellFinger;
        private float _spellIdle;
        private bool _teachSigns;
        private bool _teachFinale;
        private float _spellHandTime = -1f;
        private float _gaugeShown;
        internal bool _revealFromSpell;

        private float _shakeClock;
        private float _shakeZoom = 1f;
        private float _kick;
        private Vector2 _kickWay = Vector2.right;
        private bool _shaken;

        private bool _spellBot;
        private int _botSign = -1;
        private int _botTarget = -1;
        private Vector2 _botFrom;
        private Vector2 _botFinger;
        private float _botT;
        private float _botClock;

        internal void InitSpell(VisualElement root)
        {
            _spellTouch = root.Q(UiNames.PotionRitualSpellTouch);
            _spellSign = root.Q(UiNames.PotionRitualSpellSign);
            _spellSigns = root.Q(UiNames.PotionRitualSpellSigns);
            _spellTitle = root.Q<Label>(UiNames.PotionRitualSpellTitle);
            _spellTag = root.Q(UiNames.PotionRitualSpellTag);
            _gauge = root.Q(UiNames.PotionRitualGauge);
            _gaugeGlass = root.Q(UiNames.PotionRitualGaugeGlass);
            _gaugeGlow = OrderFx.Glow(_path._orders._dotTexture);
            _gauge.Insert(0, _gaugeGlow);
            _spellTouch.RegisterCallback<PointerDownEvent>(SpellDown);
            _spellTouch.RegisterCallback<PointerMoveEvent>(SpellMove);
            _spellTouch.RegisterCallback<PointerUpEvent>(e => SpellLetGo(e.pointerId));
            _spellTouch.RegisterCallback<PointerCancelEvent>(e => SpellLetGo(e.pointerId));
            _spellTouch.RegisterCallback<PointerCaptureOutEvent>(e => SpellLetGo(e.pointerId));
            _spellSign.generateVisualContent += DrawSpellSign;
            _spellSigns.generateVisualContent += DrawSpellSigns;
            _gaugeGlass.generateVisualContent += DrawGauge;
            _spellBot = AppStart.SpellBot;
        }

        internal void PrepareSpell()
        {
            _spellShown = null;
            _spellFade = 0f;
            _signFlash = 0f;
            _signOut = null;
            _trail.Clear();
            _spellPointer = -1;
            _spellHandTime = -1f;
            _revealFromSpell = false;
            _kick = 0f;
            Unshake();
            ShowSpellParts(false, 0f);
        }

        internal void DropSpellFinger()
        {
            if (_spellPointer >= 0 && _spellTouch.HasPointerCapture(_spellPointer))
            {
                _spellTouch.ReleasePointer(_spellPointer);
            }

            _spellPointer = -1;
            _spellTouch.AddToClassList(ScreenHost.HiddenClass);
            _kick = 0f;
            Unshake();
        }

        internal void TickSpell(float dt)
        {
            PotionOrder order = _path._course.Order;
            bool live = order.CanSeal && _path._ritual._streaming < 0 && !_path._changing && _path._ritual._ritualLaid.width > 1f;
            Spell spell = live ? order.BeginSpell() : null;
            if (spell != null && spell != _spellShown)
            {
                BeginSpellView(spell);
            }

            _spellFade = Mathf.MoveTowards(_spellFade, spell != null ? 1f : 0f, dt / SpellFadeTime);
            if (spell == null && _spellFade <= 0f && _spellShown != null)
            {
                _spellShown = null;
                StopSpellHand();
            }

            ShowSpellParts(spell != null, _spellFade);
            if (!order.RevealReady && _spellShown != null)
            {
                _path._ritual._ritualTip.style.opacity = 1f - _spellFade;
                _path._ritual._dim.style.opacity = 0.35f * _spellFade;
            }

            if (spell == null)
            {
                Shake(dt, 0f);
                return;
            }

            bool still = _path._orders._pauseShown;
            if (!still)
            {
                _spellClock += dt;
                _spellTime += dt;
                _spellIdle += dt;
                spell.Tick(dt);
                if (_spellBot)
                {
                    TickSpellBot(spell, dt);
                }
            }

            if (spell.Phase != _spellPhase)
            {
                EnterSpellPhase(spell);
            }

            if (spell.Phase == SpellPhase.Done && !still && _path._course.Order.Spell == spell)
            {
                SpellDone(spell);
            }

            _signFlash = Mathf.Max(0f, _signFlash - dt / SignFlashTime);
            _signIn = Mathf.Min(1f, _signIn + dt / SignInTime);
            for (int i = 0; i < _trail.Count; i++)
            {
                Vector4 point = _trail[i];
                point.z += dt;
                _trail[i] = point;
            }

            while (_trail.Count > 0 && _trail[0].z > TrailLife)
            {
                _trail.RemoveAt(0);
            }

            _gaugeShown = Mathf.Lerp(_gaugeShown, spell.Drive, 1f - Mathf.Exp(-dt * 12f));
            ShowGaugeGlow();
            ShowSpellWords(spell);
            BoilSpell(spell, dt);
            TickSpellHand(spell, dt);
            float shake = 0f;
            if (!still && spell.Phase == SpellPhase.Boil)
            {
                shake = BoilShake * Mathf.Clamp01(_spellTime / 0.3f);
            }
            else if (!still && spell.Phase == SpellPhase.Finale)
            {
                shake = FinaleShake * spell.Drive * spell.Drive;
            }

            Shake(dt, shake);
            _spellSign.MarkDirtyRepaint();
            _spellSigns.MarkDirtyRepaint();
            _gaugeGlass.MarkDirtyRepaint();
        }

        private void BeginSpellView(Spell spell)
        {
            _spellShown = spell;
            _spellPhase = spell.Phase;
            _spellTime = 0f;
            _spellIdle = 0f;
            _spellWordsShown = null;
            _spellSignsOf = new Sign[spell.SignCount];
            for (int i = 0; i < spell.SignCount; i++)
            {
                _spellSignsOf[i] = Spell.SignOf(spell.ColorOf(i));
            }

            float top = SignsRowBottom + 16f;
            float bottom = _path._ritual._mouth.y - _path._ritual._mouthHalf.y - 70f;
            _signHalf = Mathf.Clamp((bottom - top) / 2f, 120f, SignHalfMost);
            _signCenter = new Vector2(_path._ritual._mouth.x, (top + bottom) / 2f);
            _signFlash = 0f;
            _signOut = null;
            _signIn = spell.Phase == SpellPhase.Signs ? 0f : 1f;
            _gaugeShown = spell.Drive;
            _trail.Clear();
            _spellPointer = -1;
            _botSign = -1;
            _botTarget = -1;
            _botClock = 0f;
            bool first = !_path._shopView.Covers && _path._course.Coaching.ForSpell();
            _teachSigns = first;
            _teachFinale = first;
            _path._ritual.StopRitualHand();
            _path.Log("the spell begins at " + spell.Phase + (first ? ", shown by the hand" : string.Empty));
            if (spell.Phase == SpellPhase.Boil)
            {
                Kick(8f);
                _path._audio.Play(Sounds.Mix);
                if (!_path._game.Preferences.ShortMotion)
                {
                    _path._ritual._ritualSparks.Burst(_path._ritual._mouth, 40, 160f, 520f, 0.4f, 0.9f, 12f, 26f, Color.Lerp(_path._ritual._brewColor, Color.white, 0.4f), 2f, -600f, -90f, 120f);
                }
            }
        }

        private void EnterSpellPhase(Spell spell)
        {
            _spellPhase = spell.Phase;
            _spellTime = 0f;
            _spellIdle = 0f;
            _spellWordsShown = null;
            _botClock = 0f;
            if (spell.Phase == SpellPhase.Signs)
            {
                _signIn = 0f;
                _path.Log("the spell's signs");
            }
            else if (spell.Phase == SpellPhase.Finale)
            {
                _path.Log("the spell's finale");
                Kick(14f);
                if (!_path._game.Preferences.ShortMotion)
                {
                    _path._ritual._ritualSparks.Burst(_path._ritual._mouth, 80, 240f, 900f, 0.5f, 1.2f, 12f, 30f, OrderPresenter.Gold, 1.6f, 200f);
                }
            }
        }

        private void ShowSpellParts(bool live, float fade)
        {
            bool drawn = _spellShown != null && fade > 0f;
            _spellTouch.EnableInClassList(ScreenHost.HiddenClass, !live);
            _path._ritual._bowl.pickingMode = live ? PickingMode.Ignore : PickingMode.Position;
            foreach (VisualElement part in new[] { _spellSign, _spellSigns, _spellTag, _spellTitle, _gauge })
            {
                part.EnableInClassList(ScreenHost.HiddenClass, !drawn);
                part.style.opacity = fade;
            }
        }

        private void ShowSpellWords(Spell spell)
        {
            string title = spell.Phase == SpellPhase.Boil ? TextKeys.SpellBoilTitle : spell.Phase == SpellPhase.Signs ? TextKeys.SpellSignTitle : TextKeys.SpellFinaleTitle;
            string words = spell.Phase == SpellPhase.Boil ? TextKeys.SpellBoilWords : spell.Phase == SpellPhase.Signs ? TextKeys.SpellSignWords : TextKeys.SpellFinaleWords;
            if (title != _spellWordsShown)
            {
                _spellWordsShown = title;
                _path.SetLabel(UiNames.PotionRitualSpellTitle, _path._ui.Text.Get(title));
                _path.SetLabel(UiNames.PotionRitualSpellWords, _path._ui.Text.Get(words));
            }

            float beat = spell.Phase == SpellPhase.Finale && !_path._game.Preferences.ShortMotion ? 1f + 0.05f * Mathf.Sin(_spellClock * 14f) : 1f;
            _spellTitle.style.scale = new Scale(Vector3.one * beat);
        }

        private void BoilSpell(Spell spell, float dt)
        {
            float heat = spell.Phase == SpellPhase.Boil ? 0.75f * Mathf.Clamp01(_spellTime / 0.4f) : spell.Phase == SpellPhase.Signs ? 0.45f + 0.3f * spell.Drive : 0.55f + 0.45f * spell.Drive;
            _path._ritual._heat = Mathf.Max(_path._ritual._heat, heat);
            if (_path._game.Preferences.ShortMotion || _path._orders._pauseShown || _path._palette == null)
            {
                return;
            }

            float rate = spell.Phase == SpellPhase.Boil ? 34f : spell.Phase == SpellPhase.Signs ? 8f : 14f + 30f * spell.Drive;
            if (_path._ritual._bubbles.Next(0f, 1f) < dt * rate)
            {
                Vector2 from = _path._ritual._mouth + new Vector2(_path._ritual._bubbles.Next(-_path._ritual._mouthHalf.x * 0.8f, _path._ritual._mouthHalf.x * 0.8f), _path._ritual._bubbles.Next(-_path._ritual._mouthHalf.y * 0.6f, _path._ritual._mouthHalf.y * 0.4f));
                _path._ritual._bubbles.Emit(from, new Vector2(_path._ritual._bubbles.Next(-20f, 20f), _path._ritual._bubbles.Next(-90f, -30f)), _path._ritual._bubbles.Next(0.3f, 0.7f), _path._ritual._bubbles.Next(22f, 48f), Color.Lerp(_path._ritual._brewColor, Color.white, 0.55f), 0f, 0f, 0f, false, 1.6f);
            }

            if (_path._ritual._ritualSparks.Next(0f, 1f) < dt * rate * 0.5f)
            {
                Vector2 from = _path._ritual._mouth + new Vector2(_path._ritual._ritualSparks.Next(-_path._ritual._mouthHalf.x * 0.7f, _path._ritual._mouthHalf.x * 0.7f), -_path._ritual._mouthHalf.y * 0.3f);
                _path._ritual._ritualSparks.Emit(from, new Vector2(_path._ritual._ritualSparks.Next(-110f, 110f), _path._ritual._ritualSparks.Next(-420f, -200f)), _path._ritual._ritualSparks.Next(0.4f, 0.8f), _path._ritual._ritualSparks.Next(10f, 20f), Color.Lerp(_path._ritual._brewColor, Color.white, 0.3f), 1f, -900f);
            }

            if (spell.Phase == SpellPhase.Finale && _path._ritual._smoke.Next(0f, 1f) < dt * (4f + 10f * spell.Drive))
            {
                Color essence = _path._palette.LiquidOf(spell.ColorOf(_spellRandom.Next(spell.SignCount)));
                Vector2 from = _path._ritual._mouth + new Vector2(_path._ritual._smoke.Next(-_path._ritual._mouthHalf.x * 0.6f, _path._ritual._mouthHalf.x * 0.6f), -_path._ritual._mouthHalf.y);
                _path._ritual._smoke.Emit(from, new Vector2(_path._ritual._smoke.Next(-40f, 40f), _path._ritual._smoke.Next(-320f, -200f)), _path._ritual._smoke.Next(1f, 1.6f), _path._ritual._smoke.Next(56f, 90f), SpellArt.Fade(essence, 0.45f), 0.5f, 0f, 0f, false, 2.4f);
            }
        }

        private Spell SpellTaking()
        {
            Spell spell = _spellShown;
            PotionOrder order = _path._course.Order;
            if (spell == null || _path._face != PathPresenter.Face.OrderRitual || _path._orders._pauseShown || _path._changing || !order.CanSeal || order.Spell != spell)
            {
                return null;
            }

            return spell;
        }

        private void SpellDown(PointerDownEvent e)
        {
            Spell spell = SpellTaking();
            if (spell == null || e.button != 0)
            {
                return;
            }

            var at = (Vector2)_path._orders._ritualBoard.WorldToLocal(e.position);
            if (spell.Phase == SpellPhase.Finale)
            {
                SpellTapAt(spell, at);
                return;
            }

            if (spell.Phase != SpellPhase.Signs || _spellPointer >= 0)
            {
                return;
            }

            _spellPointer = e.pointerId;
            _spellTouch.CapturePointer(e.pointerId);
            _spellFinger = at;
            AddTrail(at, true);
            TraceAt(spell, at);
        }

        private void SpellMove(PointerMoveEvent e)
        {
            if (e.pointerId != _spellPointer)
            {
                return;
            }

            Spell spell = SpellTaking();
            if (spell == null || spell.Phase != SpellPhase.Signs)
            {
                return;
            }

            var at = (Vector2)_path._orders._ritualBoard.WorldToLocal(e.position);
            TraceTo(spell, _spellFinger, at);
            _spellFinger = at;
        }

        private void SpellLetGo(int pointerId)
        {
            if (pointerId != _spellPointer)
            {
                return;
            }

            if (_spellTouch.HasPointerCapture(pointerId))
            {
                _spellTouch.ReleasePointer(pointerId);
            }

            _spellPointer = -1;
        }

        private void TraceTo(Spell spell, Vector2 from, Vector2 to)
        {
            AddTrail(to, false);
            int sign = spell.SignIndex;
            float step = Mathf.Max(4f, Spell.Reach * _signHalf * 0.5f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / step));
            for (int k = 1; k <= steps && spell.Phase == SpellPhase.Signs && spell.SignIndex == sign; k++)
            {
                TraceAt(spell, Vector2.Lerp(from, to, (float)k / steps));
            }
        }

        private void TraceAt(Spell spell, Vector2 at)
        {
            if (_signIn < 0.5f)
            {
                return;
            }

            int sign = spell.SignIndex;
            int color = spell.ColorOf(sign);
            if (!spell.Trace((at.x - _signCenter.x) / _signHalf, (at.y - _signCenter.y) / _signHalf))
            {
                return;
            }

            bool traced = spell.SignIndex != sign || spell.Phase != SpellPhase.Signs;
            IReadOnlyList<SignPoint> points = traced ? _spellSignsOf[sign].Points : spell.Points;
            SignPoint lit = points[spell.LastLit];
            Vector2 spot = _signCenter + new Vector2(lit.X, lit.Y) * _signHalf;
            Color liquid = _path._palette.LiquidOf(color);
            _spellIdle = 0f;
            _teachSigns = false;
            StopSpellHand();
            _path._audio.Play(Sounds.Click);
            if (!_path._game.Preferences.ShortMotion)
            {
                _path._ritual._ritualSparks.Burst(spot, 12, 90f, 300f, 0.25f, 0.55f, 10f, 22f, Color.Lerp(liquid, Color.white, 0.5f), 2.2f);
                _path._ritual._ritualGlints.Emit(spot, Vector2.zero, 0.35f, 70f, Color.white);
            }

            if (!traced)
            {
                return;
            }

            _signOut = _spellSignsOf[sign];
            _signOutColor = color;
            _signFlash = 1f;
            _signIn = 0f;
            _path._audio.Play(Sounds.Helper);
            _path.Log("sign " + (sign + 1).ToString(CultureInfo.InvariantCulture) + " of " + spell.SignCount.ToString(CultureInfo.InvariantCulture) + " traced");
            Kick(6f);
            if (_path._game.Preferences.ShortMotion)
            {
                return;
            }

            _path._ritual._ritualSparks.Burst(_signCenter, 70, 200f, 700f, 0.5f, 1.1f, 12f, 30f, Color.Lerp(liquid, Color.white, 0.3f), 1.8f);
            _path._ritual._ritualGlints.Burst(_signCenter, 8, 100f, 400f, 0.4f, 0.8f, 60f, 100f, Color.white, 2f);
            for (int k = 0; k < 10; k++)
            {
                Vector2 from = _path._ritual._mouth + new Vector2(_path._ritual._smoke.Next(-_path._ritual._mouthHalf.x * 0.6f, _path._ritual._mouthHalf.x * 0.6f), -_path._ritual._mouthHalf.y);
                _path._ritual._smoke.Emit(from, new Vector2(_path._ritual._smoke.Next(-30f, 30f), _path._ritual._smoke.Next(-320f, -220f)), _path._ritual._smoke.Next(1f, 1.6f), _path._ritual._smoke.Next(60f, 100f), SpellArt.Fade(liquid, 0.5f), 0.5f, 0f, 0f, false, 2.4f);
            }
        }

        private void SpellTapAt(Spell spell, Vector2 at)
        {
            if (!spell.Tap())
            {
                return;
            }

            _spellIdle = 0f;
            _teachFinale = false;
            StopSpellHand();
            if (spell.Taps == 1)
            {
                _path.Log("the finale's first tap");
            }

            _path._audio.Play(Sounds.Click);
            Kick(TapKick);
            if (!_path._game.Preferences.ShortMotion)
            {
                _path._ritual._ritualGlints.Emit(at, Vector2.zero, 0.3f, 90f, new Color(1f, 1f, 1f, 0.9f));
                _path._ritual._bubbles.Emit(at, Vector2.zero, 0.35f, 70f, SpellArt.Fade(OrderPresenter.Gold, 0.95f), 0f, 0f, 0f, false, 3.2f);
                _path._ritual._ritualSparks.Burst(_path._ritual._mouth - new Vector2(0f, _path._ritual._mouthHalf.y), 16, 300f, 900f, 0.4f, 0.9f, 12f, 28f, Color.Lerp(OrderPresenter.Gold, Color.white, 0.3f), 1.4f, -700f, -90f, 110f);
            }

            if (spell.Phase == SpellPhase.Done)
            {
                SpellDone(spell);
            }
        }

        private void SpellDone(Spell spell)
        {
            _path.Log("the spell is done after " + spell.Taps.ToString(CultureInfo.InvariantCulture) + " taps");
            _gaugeShown = 1f;
            Kick(26f);
            PotionOrder order = _path._course.Order;
            _revealFromSpell = true;
            if (order.SealBySpell())
            {
                _path.Log("brewed" + (order.SaveFailed ? ", its save failed: " + order.SaveProblem : string.Empty));
            }
            else
            {
                _revealFromSpell = false;
            }
        }

        private void TickSpellBot(Spell spell, float dt)
        {
            if (spell.Phase == SpellPhase.Signs)
            {
                if (_botSign != spell.SignIndex)
                {
                    _botSign = spell.SignIndex;
                    _botTarget = -1;
                    _botClock = 0f;
                }

                _botClock += dt;
                if (_botClock < BotWait)
                {
                    return;
                }

                if (_botTarget < 0 || spell.IsLit(_botTarget))
                {
                    int next = NextBotPoint(spell);
                    if (next < 0)
                    {
                        return;
                    }

                    Vector2 to = _signCenter + new Vector2(spell.Points[next].X, spell.Points[next].Y) * _signHalf;
                    bool down = _botTarget >= 0;
                    _botFrom = down ? _botFinger : to;
                    _botFinger = _botFrom;
                    _botTarget = next;
                    _botT = 0f;
                    if (!down)
                    {
                        AddTrail(to, true);
                    }
                }

                _botT += dt / BotPoint;
                SignPoint target = spell.Points[_botTarget];
                var at = Vector2.Lerp(_botFrom, _signCenter + new Vector2(target.X, target.Y) * _signHalf, Mathf.Clamp01(_botT));
                TraceTo(spell, _botFinger, at);
                _botFinger = at;
                return;
            }

            if (spell.Phase != SpellPhase.Finale)
            {
                return;
            }

            _botClock += dt;
            if (_botClock < BotTap)
            {
                return;
            }

            _botClock -= BotTap;
            float a = (float)_spellRandom.NextDouble() * Mathf.PI * 2f;
            float r = (float)_spellRandom.NextDouble() * _signHalf * 0.6f;
            SpellTapAt(spell, _signCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }

        private static int NextBotPoint(Spell spell)
        {
            foreach (SignStroke stroke in spell.Strokes)
            {
                foreach (int place in stroke.Points)
                {
                    if (!spell.IsLit(place))
                    {
                        return place;
                    }
                }
            }

            return -1;
        }

        private void AddTrail(Vector2 at, bool start)
        {
            if (!start && _trail.Count > 0 && Vector2.Distance(new Vector2(_trail[_trail.Count - 1].x, _trail[_trail.Count - 1].y), at) < 6f)
            {
                return;
            }

            _trail.Add(new Vector4(at.x, at.y, 0f, start ? 1f : 0f));
            if (_trail.Count > 64)
            {
                _trail.RemoveAt(0);
            }
        }

        private void TickSpellHand(Spell spell, float dt)
        {
            bool show = _path._hand != null && !_path._orders._pauseShown && _spellPointer < 0 && !_spellBot
                && (spell.Phase == SpellPhase.Signs && (_teachSigns || _spellIdle > SpellIdle) && _signIn >= 1f
                    || spell.Phase == SpellPhase.Finale && (_teachFinale || _spellIdle > FinaleIdle));
            if (!show)
            {
                StopSpellHand();
                return;
            }

            if (_spellHandTime < 0f)
            {
                _spellHandTime = 0f;
                _path.Log("the hand shows the spell's " + (spell.Phase == SpellPhase.Signs ? "sign" : "finale"));
            }
            else
            {
                _spellHandTime += dt;
            }

            if (spell.Phase == SpellPhase.Finale)
            {
                float press = Mathf.Clamp01(Mathf.Sin(_spellHandTime * Mathf.PI * 6f));
                PlaceSpellHand(_signCenter + new Vector2(60f, 90f), Mathf.Clamp01(_spellHandTime / 0.15f), press, true);
                return;
            }

            SignStroke stroke = spell.Strokes[0];
            int segments = SpellArt.Segments(stroke);
            float cycle = (_spellHandTime % (SpellHandTrace + SpellHandRest)) / SpellHandTrace;
            if (cycle > 1f || segments < 1)
            {
                _path._ritual._ritualHand.style.opacity = 0f;
                _path._ritual._ritualRing.AddToClassList(ScreenHost.HiddenClass);
                return;
            }

            float u = cycle * segments;
            int i = Mathf.Min(segments - 1, Mathf.FloorToInt(u));
            Vector2 a = SpellArt.At(spell.Points, stroke, i, _signCenter, _signHalf);
            Vector2 b = SpellArt.At(spell.Points, stroke, i + 1, _signCenter, _signHalf);
            float opacity = Mathf.Clamp01(cycle / 0.08f) * Mathf.Clamp01((1f - cycle) / 0.08f);
            PlaceSpellHand(Vector2.Lerp(a, b, u - i), opacity, 0.3f, false);
        }

        private void PlaceSpellHand(Vector2 tip, float opacity, float press, bool ring)
        {
            float height = PathPresenter.HandHeight * PathPresenter.PointsPerUnit;
            float width = height * _path._hand.rect.width / _path._hand.rect.height;
            _path._ritual._ritualHand.RemoveFromClassList(ScreenHost.HiddenClass);
            _path._ritual._ritualHand.style.left = tip.x - _path._handPivot.x * width;
            _path._ritual._ritualHand.style.top = tip.y - _path._handPivot.y * height;
            _path._ritual._ritualHand.style.opacity = opacity;
            _path._ritual._ritualHand.style.scale = new Scale(Vector3.one * (1f - 0.12f * press));
            _path._ritual._ritualRing.EnableInClassList(ScreenHost.HiddenClass, !ring);
            if (ring)
            {
                float size = PathPresenter.RingSize * PathPresenter.PointsPerUnit * (1f + 0.5f * press);
                _path._ritual._ritualRing.style.left = tip.x - size / 2f;
                _path._ritual._ritualRing.style.top = tip.y - size / 2f;
                _path._ritual._ritualRing.style.width = size;
                _path._ritual._ritualRing.style.height = size;
                _path._ritual._ritualRing.style.opacity = opacity * (1f - 0.6f * press);
            }
        }

        private void StopSpellHand()
        {
            if (_spellHandTime < 0f)
            {
                return;
            }

            _spellHandTime = -1f;
            _path._ritual._ritualHand.style.scale = new Scale(Vector3.one);
            _path._ritual.StopRitualHand();
        }

        private void Kick(float points)
        {
            float a = (float)_spellRandom.NextDouble() * Mathf.PI * 2f;
            _kickWay = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            _kick = Mathf.Min(_kick + points, ShakeMost);
        }

        private void Shake(float dt, float points)
        {
            _shakeClock += dt;
            _kick *= Mathf.Exp(-dt * 9f);
            if (_path._game.Preferences.ShortMotion || _path._orders._pauseShown)
            {
                points = 0f;
                _kick = 0f;
            }

            Vector2 offset = new Vector2(Mathf.PerlinNoise(_shakeClock * 23f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, _shakeClock * 27f) - 0.5f) * (2f * points);
            offset += _kickWay * (_kick * Mathf.Cos(_shakeClock * 55f));
            offset = Vector2.ClampMagnitude(offset, ShakeMost);
            float zoom = !_path._game.Preferences.ShortMotion && (_spellShown != null || _kick > 0.5f) ? ShakeZoom : 1f;
            _shakeZoom = Mathf.MoveTowards(_shakeZoom, zoom, dt * 0.15f);
            bool moved = offset.sqrMagnitude >= 0.04f;
            if (!moved && _shakeZoom <= 1.0001f)
            {
                Unshake();
                return;
            }

            if (!moved)
            {
                offset = Vector2.zero;
            }

            var at = new Translate(offset.x, offset.y);
            _path._ritual._ritualStage.style.translate = at;
            _spellTitle.style.translate = at;
            _spellSigns.style.translate = at;
            Vector2 pixels = offset * (_path._laidOutScale / PathPresenter.PointsPerUnit);
            _path._bg.style.translate = new Translate(pixels.x, pixels.y);
            _path._bg.style.scale = new Scale(new Vector3(_shakeZoom, _shakeZoom, 1f));
            _shaken = true;
        }

        private void Unshake()
        {
            _shakeZoom = 1f;
            if (!_shaken)
            {
                return;
            }

            var still = new Translate(0f, 0f);
            _path._ritual._ritualStage.style.translate = still;
            _spellTitle.style.translate = still;
            _spellSigns.style.translate = still;
            _path._bg.style.translate = still;
            _path._bg.style.scale = new Scale(Vector3.one);
            _shaken = false;
        }

        private void DrawSpellSign(MeshGenerationContext context)
        {
            Spell spell = _spellShown;
            if (spell == null || _path._palette == null || _signHalf < 1f)
            {
                return;
            }

            Painter2D p = context.painter2D;
            if (_signOut != null && _signFlash > 0f)
            {
                Color color = _path._palette.LiquidOf(_signOutColor);
                float grown = _signHalf * (1f + 0.3f * (1f - _signFlash));
                SpellArt.Line(p, _signOut.Points, _signOut.Strokes, _signCenter, grown, SpellArt.Fade(color, 0.4f * _signFlash), 44f);
                SpellArt.Line(p, _signOut.Points, _signOut.Strokes, _signCenter, grown, SpellArt.Fade(Color.Lerp(color, Color.white, 0.8f), _signFlash), 13f);
            }

            if (spell.Phase == SpellPhase.Signs)
            {
                Color color = _path._palette.LiquidOf(spell.ColorOf(spell.SignIndex));
                var light = Color.Lerp(color, Color.white, 0.45f);
                var core = Color.Lerp(color, Color.white, 0.82f);
                float a = OrderFx.Smooth(_signIn);
                IReadOnlyList<SignPoint> points = spell.Points;
                IReadOnlyList<SignStroke> strokes = spell.Strokes;
                SpellArt.Line(p, points, strokes, _signCenter, _signHalf, SpellArt.Fade(color, 0.12f * a), 50f);
                SpellArt.Line(p, points, strokes, _signCenter, _signHalf, SpellArt.Fade(color, 0.2f * a), 26f);
                SpellArt.Line(p, points, strokes, _signCenter, _signHalf, SpellArt.Fade(light, 0.55f * a), 7f);
                foreach (SignStroke stroke in strokes)
                {
                    int segments = SpellArt.Segments(stroke);
                    for (int i = 0; i < segments; i++)
                    {
                        if (!spell.IsLit(stroke.Points[i]) || !spell.IsLit(stroke.Points[(i + 1) % stroke.Points.Count]))
                        {
                            continue;
                        }

                        SpellArt.Segment(p, points, stroke, i, _signCenter, _signHalf, SpellArt.Fade(color, 0.55f * a), 36f);
                        SpellArt.Segment(p, points, stroke, i, _signCenter, _signHalf, SpellArt.Fade(core, a), 13f);
                    }
                }

                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 at = _signCenter + new Vector2(points[i].X, points[i].Y) * _signHalf;
                    if (spell.IsLit(i))
                    {
                        SpellArt.Disc(p, at, 32f, SpellArt.Fade(color, 0.5f * a));
                        SpellArt.Disc(p, at, 16f, SpellArt.Fade(core, a));
                        continue;
                    }

                    float pulse = 0.65f + 0.35f * Mathf.Sin(_spellClock * 5f + i * 0.7f);
                    SpellArt.Disc(p, at, 30f, SpellArt.Fade(color, 0.25f * a * pulse));
                    SpellArt.Ring(p, at, 21f, 6f, SpellArt.Fade(light, 0.95f * a));
                    SpellArt.Disc(p, at, 7f, SpellArt.Fade(Color.white, 0.9f * a * pulse));
                }
            }

            for (int i = 1; i < _trail.Count; i++)
            {
                Vector4 to = _trail[i];
                if (to.w > 0.5f)
                {
                    continue;
                }

                Vector4 from = _trail[i - 1];
                float life = 1f - to.z / TrailLife;
                if (life <= 0f)
                {
                    continue;
                }

                p.lineCap = LineCap.Round;
                p.strokeColor = SpellArt.Fade(OrderPresenter.Gold, 0.4f * life);
                p.lineWidth = 34f * life + 6f;
                p.BeginPath();
                p.MoveTo(new Vector2(from.x, from.y));
                p.LineTo(new Vector2(to.x, to.y));
                p.Stroke();
                p.strokeColor = SpellArt.Fade(Color.white, 0.9f * life);
                p.lineWidth = 11f * life + 3f;
                p.BeginPath();
                p.MoveTo(new Vector2(from.x, from.y));
                p.LineTo(new Vector2(to.x, to.y));
                p.Stroke();
            }
        }

        private void DrawSpellSigns(MeshGenerationContext context)
        {
            Spell spell = _spellShown;
            float width = _spellSigns.layout.width;
            float height = _spellSigns.layout.height;
            if (spell == null || _path._palette == null || float.IsNaN(width) || width < 1f)
            {
                return;
            }

            Painter2D p = context.painter2D;
            int count = _spellSignsOf.Length;
            for (int i = 0; i < count; i++)
            {
                var center = new Vector2(width / 2f + (i - (count - 1) / 2f) * 150f, height / 2f);
                bool traced = i < spell.SignIndex || spell.Phase == SpellPhase.Finale || spell.Phase == SpellPhase.Done;
                bool now = spell.Phase == SpellPhase.Signs && i == spell.SignIndex;
                Color color = _path._palette.LiquidOf(spell.ColorOf(i));
                Sign sign = _spellSignsOf[i];
                SpellArt.Disc(p, center, 46f, new Color(0.07f, 0.04f, 0.02f, 0.62f));
                SpellArt.Ring(p, center, 46f, 4f, SpellArt.Fade(OrderPresenter.Gold, now ? 0.95f : traced ? 0.7f : 0.3f));
                float half = now && !_path._game.Preferences.ShortMotion ? 31f * (1f + 0.07f * Mathf.Sin(_spellClock * 6f)) : 29f;
                if (traced || now)
                {
                    SpellArt.Line(p, sign.Points, sign.Strokes, center, half, SpellArt.Fade(color, 0.45f), 16f);
                }

                SpellArt.Line(p, sign.Points, sign.Strokes, center, half, traced ? Color.Lerp(color, Color.white, 0.55f) : SpellArt.Fade(Color.Lerp(color, Color.white, 0.2f), now ? 1f : 0.4f), 6f);
            }
        }

        private void DrawGauge(MeshGenerationContext context)
        {
            float width = _gaugeGlass.layout.width;
            float height = _gaugeGlass.layout.height;
            if (_spellShown == null || float.IsNaN(width) || width < 1f || height < 200f)
            {
                return;
            }

            SpellArt.Gauge(context.painter2D, width, height, _gaugeShown, Mathf.Max(0.2f, _gaugeShown) * GaugeFlicker(), _spellClock);
        }

        private void ShowGaugeGlow()
        {
            Rect glass = _gaugeGlass.layout;
            if (float.IsNaN(glass.width) || glass.width < 1f)
            {
                return;
            }

            OrderFx.Center(_gaugeGlow, glass.center + new Vector2(0f, glass.height * 0.1f), 300f, glass.height * 1.25f);
            _gaugeGlow.style.unityBackgroundImageTintColor = OrderPresenter.Ember;
            _gaugeGlow.style.opacity = 0.75f * Mathf.Clamp01((_gaugeShown - 0.5f) * 2f) * GaugeFlicker();
        }

        private float GaugeFlicker()
        {
            return _path._game.Preferences.ShortMotion ? 1f : 0.85f + 0.15f * Mathf.Sin(_spellClock * 17f);
        }
    }
}
