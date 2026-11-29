using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class Coach
    {
        public const string ShadeClass = "potion-coach-shade";

        public const float Blink = 1.6f;

        private const string GlowClass = "potion-coach-glow";
        private const string GlowSoftClass = "potion-coach-glow-soft";
        private const float TapCycle = 1.8f;
        private const float MoveCycle = 2.8f;
        private const float ShadeAlpha = 0.74f;
        private const int ShadeStep = 4;
        private const float HoleMargin = 18f;
        private const float HoleRadius = 36f;
        private const float Feather = 14f;
        private const float GlowMargin = 12f;
        private const float CardGap = 44f;

        private const float LowCardGap = 18f;
        private const float BottomRow = 0.82f;
        private const float HandTilt = 22f;
        private const float HandReach = 60f;
        private const float RingSize = 96f;

        private static readonly Color ShadeColor = new Color32(0x07, 0x0A, 0x0C, 0xFF);

        private readonly VisualElement _layer;
        private readonly VisualElement _board;
        private readonly Shade _shade;
        private readonly VisualElement[] _glows;
        private readonly VisualElement _card;
        private readonly Label _words;
        private readonly VisualElement _hand;
        private readonly VisualElement _ring;
        private readonly float _handAspect;
        private readonly Vector2 _handPivot;
        private readonly List<Rect> _glowRects = new List<Rect>();
        private readonly List<Rect> _holes = new List<Rect>();
        private Texture2D _shadeTexture;
        private string _shadeKey = string.Empty;
        private float _time;
        private float _handTime;
        private Vector2 _from;
        private Vector2 _to;
        private bool _moves;
        private bool _handOn;
        private bool _passThrough = true;
        private float _handHeight;

        public Coach(VisualElement layer, VisualElement board, VisualElement[] glows, VisualElement card, Label words, VisualElement hand, VisualElement ring, Sprite handSprite, Vector2 handPivot)
        {
            _layer = layer;
            _board = board;
            _glows = glows;
            _card = card;
            _words = words;
            _hand = hand;
            _ring = ring;
            _handPivot = handPivot;
            _handAspect = handSprite != null ? handSprite.rect.width / handSprite.rect.height : 0.7f;
            if (handSprite != null)
            {
                _hand.style.backgroundImage = new StyleBackground(handSprite);
                _hand.style.transformOrigin = new TransformOrigin(Length.Percent(handPivot.x * 100f), Length.Percent(handPivot.y * 100f));
            }

            foreach (VisualElement glow in _glows)
            {
                glow.AddToClassList(GlowClass);
                var soft = new VisualElement { pickingMode = PickingMode.Ignore };
                soft.AddToClassList(GlowSoftClass);
                glow.Add(soft);
            }

            _shade = new Shade(this) { pickingMode = PickingMode.Position };
            _shade.AddToClassList(ShadeClass);
            _shade.AddToClassList(ScreenHost.HiddenClass);
            _shade.RegisterCallback<PointerDownEvent>(OnShade);
            layer.Insert(0, _shade);
            Hide();
        }

        public bool SpotlightUp { get; private set; }

        public bool TakeDismissed()
        {
            bool dismissed = _dismissed;
            _dismissed = false;
            return dismissed;
        }

        private bool _dismissed;
        private float _dismissedAt = -1f;

        public bool Swallows => _dismissedAt >= 0f && Time.unscaledTime - _dismissedAt < 0.3f;

        public void Glow(IReadOnlyList<Rect> targets)
        {
            _glowRects.Clear();
            if (targets != null)
            {
                for (int i = 0; i < targets.Count && i < _glows.Length; i++)
                {
                    _glowRects.Add(targets[i]);
                }
            }

            for (int i = 0; i < _glows.Length; i++)
            {
                bool shown = i < _glowRects.Count;
                _glows[i].EnableInClassList(ScreenHost.HiddenClass, !shown);
                if (!shown)
                {
                    continue;
                }

                Rect r = _glowRects[i];
                _glows[i].style.left = r.xMin - GlowMargin;
                _glows[i].style.top = r.yMin - GlowMargin;
                _glows[i].style.width = r.width + GlowMargin * 2f;
                _glows[i].style.height = r.height + GlowMargin * 2f;
            }
        }

        public void Spotlight(IReadOnlyList<Rect> holes, string words, Vector2 from, Vector2? to, float handHeight, bool passThrough = true)
        {
            _passThrough = passThrough;
            _holes.Clear();
            _holes.AddRange(holes);
            _shadeKey = string.Empty;
            SpotlightUp = true;
            DrawShade();
            _shade.RemoveFromClassList(ScreenHost.HiddenClass);
            Glow(holes);

            _words.text = words ?? string.Empty;
            _card.EnableInClassList(ScreenHost.HiddenClass, string.IsNullOrEmpty(words));
            PlaceCard();

            _from = from;
            _to = to ?? from;
            _moves = to.HasValue;
            _handHeight = handHeight;
            _handTime = 0f;
            _handOn = handHeight > 0f;
            if (!_handOn)
            {
                _hand.AddToClassList(ScreenHost.HiddenClass);
                _ring.AddToClassList(ScreenHost.HiddenClass);
            }
        }

        public void HideSpotlight()
        {
            if (!SpotlightUp)
            {
                return;
            }

            SpotlightUp = false;
            _holes.Clear();
            _shade.Holes.Clear();
            _shadeKey = string.Empty;
            _shade.style.backgroundImage = StyleKeyword.None;
            _shade.AddToClassList(ScreenHost.HiddenClass);
            _card.AddToClassList(ScreenHost.HiddenClass);
            _handOn = false;
            _hand.AddToClassList(ScreenHost.HiddenClass);
            _ring.AddToClassList(ScreenHost.HiddenClass);
            Glow(null);
        }

        public void Hide()
        {
            HideSpotlight();
            Glow(null);
        }

        public void Tick(float dt, bool shortMotion)
        {
            _time += dt;
            float pulse = shortMotion ? 1f : 0.5f + 0.5f * Mathf.Sin(_time * Blink * 2f * Mathf.PI);
            foreach (VisualElement glow in _glows)
            {
                glow.style.opacity = 0.35f + 0.65f * pulse;
            }

            if (SpotlightUp)
            {
                DrawShade();
            }

            if (_handOn)
            {
                _handTime += dt;
                DrawHand(shortMotion);
            }
        }

        public float Pulse(bool shortMotion)
        {
            return shortMotion ? 1f : 0.5f + 0.5f * Mathf.Sin(_time * Blink * 2f * Mathf.PI);
        }

        private void OnShade(PointerDownEvent e)
        {
            _dismissed = true;
            _dismissedAt = Time.unscaledTime;
            HideSpotlight();
            e.StopPropagation();
        }

        private void PlaceCard()
        {
            if (_holes.Count == 0)
            {
                return;
            }

            float top = float.MaxValue;
            float bottom = float.MinValue;
            foreach (Rect h in _holes)
            {
                top = Mathf.Min(top, h.yMin - HoleMargin);
                bottom = Mathf.Max(bottom, h.yMax + HoleMargin);
            }

            float height = _board.layout.height > 1f ? _board.layout.height : 2259f;
            if (top > height * 0.4f)
            {
                _card.style.top = StyleKeyword.Auto;
                _card.style.bottom = height - (top - (top > height * BottomRow ? LowCardGap : CardGap));
            }
            else
            {
                _card.style.bottom = StyleKeyword.Auto;
                _card.style.top = bottom + CardGap;
            }
        }

        private void DrawShade()
        {
            Vector2 size = _layer.layout.size;
            if (float.IsNaN(size.x) || size.x < 1f || size.y < 1f)
            {
                return;
            }

            var local = new List<Rect>(_holes.Count);
            var key = new StringBuilder();
            key.Append(Mathf.RoundToInt(size.x)).Append('x').Append(Mathf.RoundToInt(size.y));
            foreach (Rect h in _holes)
            {
                var grown = new Rect(h.xMin - HoleMargin, h.yMin - HoleMargin, h.width + HoleMargin * 2f, h.height + HoleMargin * 2f);
                Rect r = _board.ChangeCoordinatesTo(_layer, grown);
                local.Add(r);
                key.Append(';').Append(Mathf.RoundToInt(r.x).ToString(CultureInfo.InvariantCulture)).Append(',').Append(Mathf.RoundToInt(r.y).ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(Mathf.RoundToInt(r.width).ToString(CultureInfo.InvariantCulture)).Append(',').Append(Mathf.RoundToInt(r.height).ToString(CultureInfo.InvariantCulture));
            }

            string k = key.ToString();
            if (k == _shadeKey)
            {
                return;
            }

            _shadeKey = k;
            _shade.Holes.Clear();
            _shade.Holes.AddRange(local);
            float scale = _board.worldTransform.lossyScale.x;
            float radius = HoleRadius * (scale > 0f ? scale : 1f);
            float feather = Feather * (scale > 0f ? scale : 1f);
            int w = Mathf.Max(8, Mathf.CeilToInt(size.x / ShadeStep));
            int hgt = Mathf.Max(8, Mathf.CeilToInt(size.y / ShadeStep));
            if (_shadeTexture == null || _shadeTexture.width != w || _shadeTexture.height != hgt)
            {
                if (_shadeTexture != null)
                {
                    Object.Destroy(_shadeTexture);
                }

                _shadeTexture = new Texture2D(w, hgt, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Coach shade" };
            }

            var pixels = new Color32[w * hgt];
            for (int py = 0; py < hgt; py++)
            {
                float y = size.y - (py + 0.5f) * size.y / hgt;
                for (int px = 0; px < w; px++)
                {
                    float x = (px + 0.5f) * size.x / w;
                    float a = ShadeAlpha;
                    foreach (Rect r in local)
                    {
                        float d = RoundedDistance(new Vector2(x, y), r, radius);
                        a = Mathf.Min(a, ShadeAlpha * Mathf.Clamp01(d / feather));
                    }

                    Color c = ShadeColor;
                    c.a = a;
                    pixels[py * w + px] = c;
                }
            }

            _shadeTexture.SetPixels32(pixels);
            _shadeTexture.Apply(false);
            _shade.style.backgroundImage = new StyleBackground(_shadeTexture);
        }

        private static float RoundedDistance(Vector2 p, Rect r, float radius)
        {
            Vector2 half = r.size / 2f;
            float rad = Mathf.Min(radius, Mathf.Min(half.x, half.y));
            var q = new Vector2(Mathf.Abs(p.x - r.center.x) - (half.x - rad), Mathf.Abs(p.y - r.center.y) - (half.y - rad));
            float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - rad;
        }

        private void DrawHand(bool shortMotion)
        {
            float cycle = _moves ? MoveCycle : TapCycle;
            float t = _handTime % cycle;
            Vector2 tip;
            float opacity;
            float travel;
            float ring = -1f;
            if (shortMotion)
            {
                tip = _moves && t > cycle / 2f ? _to : _from;
                opacity = 1f;
                travel = 0f;
            }
            else if (!_moves)
            {
                tip = _from;
                if (t < 0.35f)
                {
                    opacity = t / 0.35f;
                    travel = 1f - Ease(t / 0.35f);
                }
                else if (t < 0.8f)
                {
                    opacity = 1f;
                    travel = 0f;
                    ring = (t - 0.35f) / 0.45f;
                }
                else if (t < 1.3f)
                {
                    opacity = 1f;
                    travel = 0f;
                }
                else if (t < 1.6f)
                {
                    opacity = 1f - (t - 1.3f) / 0.3f;
                    travel = (t - 1.3f) / 0.3f;
                }
                else
                {
                    opacity = 0f;
                    travel = 1f;
                }
            }
            else if (t < 0.35f)
            {
                tip = _from;
                opacity = t / 0.35f;
                travel = 1f - Ease(t / 0.35f);
            }
            else if (t < 0.75f)
            {
                tip = _from;
                opacity = 1f;
                travel = 0f;
                ring = (t - 0.35f) / 0.4f;
            }
            else if (t < 1.45f)
            {
                tip = Vector2.Lerp(_from, _to, Ease((t - 0.75f) / 0.7f));
                opacity = 1f;
                travel = 0f;
            }
            else if (t < 1.85f)
            {
                tip = _to;
                opacity = 1f;
                travel = 0f;
                ring = (t - 1.45f) / 0.4f;
            }
            else if (t < 2.3f)
            {
                tip = _to;
                opacity = 1f;
                travel = 0f;
            }
            else
            {
                tip = _to;
                opacity = Mathf.Max(0f, 1f - (t - 2.3f) / 0.3f);
                travel = Mathf.Clamp01((t - 2.3f) / 0.3f);
            }

            float boardWidth = _board.layout.width > 1f ? _board.layout.width : 1080f;
            bool flip = tip.x > boardWidth / 2f;
            float tilt = HandTilt * Mathf.Deg2Rad;
            var arm = new Vector2((flip ? -1f : 1f) * Mathf.Sin(tilt), Mathf.Cos(tilt));
            Vector2 at = tip + arm * (HandReach * travel);
            float height = _handHeight;
            float width = height * _handAspect;

            float boardHeight = _board.layout.height;
            if (boardHeight > 1f)
            {
                float below = Mathf.Max(_handPivot.x, 1f - _handPivot.x) * width * Mathf.Sin(tilt) + (1f - _handPivot.y) * height * Mathf.Cos(tilt);
                at.y = Mathf.Min(at.y, boardHeight - below);
            }

            _hand.EnableInClassList(ScreenHost.HiddenClass, opacity <= 0.01f);
            _hand.style.left = at.x - _handPivot.x * width;
            _hand.style.top = at.y - _handPivot.y * height;
            _hand.style.width = width;
            _hand.style.height = height;
            _hand.style.rotate = new Rotate(new Angle(flip ? HandTilt : -HandTilt, AngleUnit.Degree));
            _hand.style.scale = new Scale(new Vector3(flip ? -1f : 1f, 1f, 1f));
            _hand.style.opacity = opacity;

            _ring.EnableInClassList(ScreenHost.HiddenClass, ring < 0f);
            if (ring >= 0f)
            {
                float size = RingSize * Mathf.Lerp(0.35f, 1f, ring);
                _ring.style.left = tip.x - size / 2f;
                _ring.style.top = tip.y - size / 2f;
                _ring.style.width = size;
                _ring.style.height = size;
                _ring.style.opacity = 1f - 0.7f * ring;
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private sealed class Shade : VisualElement
        {
            private readonly Coach _coach;

            public Shade(Coach coach)
            {
                _coach = coach;
            }

            public List<Rect> Holes { get; } = new List<Rect>();

            public override bool ContainsPoint(Vector2 localPoint)
            {
                if (!_coach.SpotlightUp || !base.ContainsPoint(localPoint))
                {
                    return false;
                }

                if (!_coach._passThrough)
                {
                    return true;
                }

                foreach (Rect h in Holes)
                {
                    if (h.Contains(localPoint))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Dispose()
        {
            if (_shadeTexture != null)
            {
                Object.Destroy(_shadeTexture);
                _shadeTexture = null;
            }
        }
    }
}
