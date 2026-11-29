using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public static class OrderFx
    {
        public static Texture2D SoftDot()
        {
            return Make(64, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Clamp01(1f - r);
                return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
            });
        }

        public static Texture2D Flame()
        {
            return Make(64, (x, y) =>
            {
                float t = (y + 1f) / 2f;
                float half = 0.92f * Mathf.Pow(1f - t, 0.7f) * Mathf.Sqrt(Mathf.Clamp01(t / 0.2f));
                if (half <= 0.001f)
                {
                    return new Color(1f, 1f, 1f, 0f);
                }

                float edge = Mathf.Clamp01((1f - Mathf.Abs(x) / half) / 0.4f);
                return new Color(1f, 1f, 1f, edge * edge * (3f - 2f * edge) * Mathf.Clamp01((1f - t) * 2.5f));
            });
        }

        public static Texture2D Ember()
        {
            return Make(64, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                float core = Mathf.Clamp01((0.32f - r) / 0.12f);
                float halo = Mathf.Clamp01(1f - r);
                return new Color(1f, 1f, 1f, Mathf.Max(core, 0.45f * halo * halo));
            });
        }

        public static Texture2D Glint()
        {
            return Make(96, (x, y) =>
            {
                float ax = Mathf.Abs(x);
                float ay = Mathf.Abs(y);
                float rays = Mathf.Max(Mathf.Clamp01(1f - ax / 0.09f - ay) * Mathf.Clamp01(1f - ay), Mathf.Clamp01(1f - ay / 0.09f - ax) * Mathf.Clamp01(1f - ax));
                float r = Mathf.Sqrt(x * x + y * y);
                float core = Mathf.Clamp01(1f - r / 0.3f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(rays * 1.4f + core * core));
            });
        }

        public static Texture2D Bubble()
        {
            return Make(64, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.14f);
                float fill = r < 0.82f ? 0.18f : 0f;
                float hx = x + 0.32f;
                float hy = y - 0.32f;
                float shine = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx + hy * hy) / 0.2f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(ring, fill) + shine));
            });
        }

        public static Texture2D Rays(int count)
        {
            return Make(256, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                float angle = Mathf.Atan2(y, x);
                float wave = 0.5f + 0.5f * Mathf.Cos(angle * count);
                float ray = Mathf.Pow(wave, 6f);
                float fall = Mathf.Clamp01(1f - r);
                return new Color(1f, 1f, 1f, ray * fall * fall);
            });
        }

        public static VisualElement Layer(string debugName)
        {
            var layer = new VisualElement { name = debugName, pickingMode = PickingMode.Ignore };
            Fill(layer);
            return layer;
        }

        public static VisualElement Glow(Texture2D dot)
        {
            var glow = new VisualElement { pickingMode = PickingMode.Ignore };
            glow.style.position = Position.Absolute;
            glow.style.backgroundImage = new StyleBackground(dot);
            return glow;
        }

        public static void Center(VisualElement element, Vector2 middle, float width, float height)
        {
            element.style.left = middle.x - width / 2f;
            element.style.top = middle.y - height / 2f;
            element.style.width = width;
            element.style.height = height;
        }

        public static void Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;
        }

        public static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        public static float Pop(float t)
        {
            t = Mathf.Clamp01(t);
            const float back = 2.2f;
            float u = t - 1f;
            return 1f + u * u * ((back + 1f) * u + back);
        }

        private static Texture2D Make(int size, Func<float, float, Color> shade)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Order fx" };
            var pixels = new Color[size * size];
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f;
                    float y = (j + 0.5f) / size * 2f - 1f;
                    pixels[j * size + i] = shade(x, y);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }

    public sealed class Motes : VisualElement
    {
        private readonly List<Mote> _motes = new List<Mote>();
        private readonly Texture2D _texture;
        private readonly System.Random _random;
        private readonly int _limit;

        public Motes(Texture2D texture, int seed, int limit)
        {
            _texture = texture;
            _random = new System.Random(seed);
            _limit = limit;
            pickingMode = PickingMode.Ignore;
            OrderFx.Fill(this);
            generateVisualContent += Draw;
        }

        public int Count => _motes.Count;

        public float Next(float from, float to)
        {
            return from + (float)_random.NextDouble() * (to - from);
        }

        public void Emit(Vector2 at, Vector2 velocity, float life, float size, Color color, float drag = 0f, float rise = 0f, float sway = 0f, bool twinkle = false, float grow = 1f)
        {
            if (_motes.Count >= _limit)
            {
                return;
            }

            _motes.Add(new Mote
            {
                Position = at,
                Velocity = velocity,
                Life = Mathf.Max(0.05f, life),
                Size = size,
                Color = color,
                Drag = drag,
                Rise = rise,
                Sway = sway,
                Phase = Next(0f, 6.283f),
                Twinkle = twinkle,
                Grow = grow,
            });
        }

        public void Burst(Vector2 at, int count, float speedFrom, float speedTo, float lifeFrom, float lifeTo, float sizeFrom, float sizeTo, Color color, float drag = 1.5f, float rise = 0f, float angle = 0f, float spread = 360f, bool twinkle = false)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (angle + Next(-spread / 2f, spread / 2f)) * Mathf.Deg2Rad;
                float speed = Next(speedFrom, speedTo);
                Emit(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, Next(lifeFrom, lifeTo), Next(sizeFrom, sizeTo), color, drag, rise, 0f, twinkle);
            }
        }

        public void Clear()
        {
            _motes.Clear();
            MarkDirtyRepaint();
        }

        public void Tick(float dt)
        {
            if (_motes.Count == 0)
            {
                return;
            }

            for (int i = _motes.Count - 1; i >= 0; i--)
            {
                Mote m = _motes[i];
                m.Age += dt;
                if (m.Age >= m.Life)
                {
                    _motes.RemoveAt(i);
                    continue;
                }

                m.Velocity.y -= m.Rise * dt;
                m.Velocity *= Mathf.Max(0f, 1f - m.Drag * dt);
                m.Position += m.Velocity * dt;
                _motes[i] = m;
            }

            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            int count = _motes.Count;
            if (count == 0 || _texture == null)
            {
                return;
            }

            MeshWriteData mesh = context.Allocate(count * 4, count * 6, _texture);
            int index = 0;
            foreach (Mote m in _motes)
            {
                float t = m.Age / m.Life;
                float fade = Mathf.Min(1f, t / 0.12f) * Mathf.Min(1f, (1f - t) / 0.35f);
                if (m.Twinkle)
                {
                    fade *= 0.55f + 0.45f * Mathf.Sin(m.Phase + m.Age * 9f);
                }

                float size = m.Size * Mathf.Lerp(1f, m.Grow, t) * 0.5f;
                float x = m.Position.x + (m.Sway > 0f ? Mathf.Sin(m.Phase + m.Age * 2.4f) * m.Sway : 0f);
                float y = m.Position.y;
                Color c = m.Color;
                c.a *= Mathf.Clamp01(fade);
                Color32 tint = c;
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - size, y - size, Vertex.nearZ), tint = tint, uv = new Vector2(0f, 1f) });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + size, y - size, Vertex.nearZ), tint = tint, uv = new Vector2(1f, 1f) });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + size, y + size, Vertex.nearZ), tint = tint, uv = new Vector2(1f, 0f) });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - size, y + size, Vertex.nearZ), tint = tint, uv = new Vector2(0f, 0f) });
                ushort b = (ushort)(index * 4);
                mesh.SetNextIndex(b);
                mesh.SetNextIndex((ushort)(b + 1));
                mesh.SetNextIndex((ushort)(b + 2));
                mesh.SetNextIndex(b);
                mesh.SetNextIndex((ushort)(b + 2));
                mesh.SetNextIndex((ushort)(b + 3));
                index++;
            }
        }

        private struct Mote
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Size;
            public Color Color;
            public float Drag;
            public float Rise;
            public float Sway;
            public float Phase;
            public bool Twinkle;
            public float Grow;
        }
    }

    public sealed class Wreath : VisualElement
    {
        private const int Leaves = 26;
        private const int Flowers = 8;

        private readonly float _turn;
        private Color _color = new Color(0.906f, 0.725f, 0.404f, 1f);

        public Wreath(int seed)
        {
            _turn = new System.Random(seed).Next(360) * Mathf.Deg2Rad;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            generateVisualContent += Draw;
        }

        public Color Color
        {
            get => _color;
            set
            {
                if (_color != value)
                {
                    _color = value;
                    MarkDirtyRepaint();
                }
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            float size = Mathf.Min(contentRect.width, contentRect.height);
            if (float.IsNaN(size) || size < 8f)
            {
                return;
            }

            Painter2D p = context.painter2D;
            var c = new Vector2(contentRect.width / 2f, contentRect.height / 2f);
            float r = size * 0.46f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            for (int pass = 0; pass < 2; pass++)
            {
                bool glow = pass == 0;
                float widthScale = glow ? 3.4f : 1f;
                p.strokeColor = new Color(_color.r, _color.g, _color.b, _color.a * (glow ? 0.22f : 0.95f));
                Ring(p, c, r * 0.86f, r * 0.02f * widthScale);
                Ring(p, c, r * 0.56f, r * 0.014f * widthScale);
                p.lineWidth = r * 0.014f * widthScale;
                for (int i = 0; i < Leaves; i++)
                {
                    float a = Mathf.PI * 2f * i / Leaves + _turn;
                    var outward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var along = new Vector2(-outward.y, outward.x);
                    Vector2 at = c + outward * r * 0.86f;
                    Leaf(p, at, (along * 0.8f + outward * 0.6f).normalized, r * 0.17f, r * 0.05f);
                    Leaf(p, at, (along * 0.8f - outward * 0.6f).normalized, r * 0.13f, r * 0.04f);
                }

                for (int i = 0; i < Flowers; i++)
                {
                    float a = Mathf.PI * 2f * (i + 0.5f) / Flowers + _turn;
                    Flower(p, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.56f, r * 0.055f);
                }
            }
        }

        private static void Leaf(Painter2D p, Vector2 at, Vector2 dir, float length, float width)
        {
            var side = new Vector2(-dir.y, dir.x);
            Vector2 mid = at + dir * (length * 0.5f);
            Vector2 tip = at + dir * length;
            p.BeginPath();
            p.MoveTo(at);
            p.QuadraticCurveTo(mid + side * width * 2f, tip);
            p.QuadraticCurveTo(mid - side * width * 2f, at);
            p.Stroke();
            p.BeginPath();
            p.MoveTo(at);
            p.LineTo(at + dir * length * 0.85f);
            p.Stroke();
        }

        private static void Flower(Painter2D p, Vector2 c, float r)
        {
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.PI * 2f * k / 6f;
                Ring(p, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, r * 0.55f, p.lineWidth);
            }

            Ring(p, c, r * 0.3f, p.lineWidth);
        }

        private static void Ring(Painter2D p, Vector2 c, float radius, float width)
        {
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(c, radius, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            p.Stroke();
        }
    }
}
