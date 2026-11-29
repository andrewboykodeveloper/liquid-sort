using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class Bubbles
    {
        public const float PictureWidth = 1170f;
        public const float PictureHeight = 2532f;
        private const int Count = 60;
        private const float Top = 60f;
        private const float Bottom = 1830f;
        private const float FadeIn = 0.06f;
        private const float Pop = 0.05f;

        private readonly Bubble[] _bubbles = new Bubble[Count];

        public Bubbles(int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < Count; i++)
            {
                float depth = (float)random.NextDouble();
                float r = Mathf.Lerp(8f, 40f, depth) * Range(random, 0.85f, 1.15f);
                bool warm = random.NextDouble() < 0.8;
                Color color = warm ? new Color(1f, Range(random, 170f, 215f) / 255f, Range(random, 90f, 140f) / 255f) : new Color(150f / 255f, 210f / 255f, 230f / 255f);
                _bubbles[i] = new Bubble
                {
                    X = Range(random, 0f, PictureWidth),
                    Y = Range(random, Top, Bottom),
                    R = r,
                    Color = color,
                    Fill = Mathf.Lerp(18f, 48f, depth) / 255f,
                    Rim = Mathf.Lerp(45f, 120f, depth) / 255f,
                    Speed = 22f + 85f * depth,
                    Sway = r * Range(random, 0.35f, 0.7f),
                    Pace = Range(random, 1.6f, 3.4f),
                    Drift = Range(random, 10f, 40f),
                    Phase = Range(random, 0f, Mathf.PI * 2f),
                };
            }
        }

        public int Length => Count;

        public float Time { get; private set; }

        public void Tick(float dt, bool still)
        {
            if (!still)
            {
                Time += dt;
            }
        }

        public void At(int index, out Vector2 centre, out float radius, out Color color, out float fill, out float rim)
        {
            Bubble b = _bubbles[index];
            float span = Bottom - Top;
            float risen = Mathf.Repeat(Bottom - b.Y + b.Speed * Time, span) / span;
            float y = Bottom - risen * span;
            float x = b.X + b.Sway * Mathf.Sin(b.Pace * Time + b.Phase) + b.Drift * Mathf.Sin(Time * 0.21f + b.Phase * 1.7f);
            float shown = Mathf.Clamp01(risen / FadeIn);
            float swell = 1f + 0.2f * risen + 0.04f * Mathf.Sin(Time * 3f + b.Phase);
            if (risen > 1f - Pop)
            {
                float popped = (risen - (1f - Pop)) / Pop;
                swell *= 1f + 0.4f * popped;
                shown *= 1f - popped;
            }

            centre = new Vector2(x, y);
            radius = b.R * swell;
            color = b.Color;
            fill = b.Fill * shown;
            rim = b.Rim * shown;
        }

        private static float Range(System.Random random, float from, float to)
        {
            return from + (float)random.NextDouble() * (to - from);
        }

        private struct Bubble
        {
            public float X;
            public float Y;
            public float R;
            public Color Color;
            public float Fill;
            public float Rim;
            public float Speed;
            public float Sway;
            public float Pace;
            public float Drift;
            public float Phase;
        }
    }

    public sealed class BubbleField : VisualElement
    {
        private readonly Bubbles _bubbles;

        public BubbleField(Bubbles bubbles)
        {
            _bubbles = bubbles;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0f;
            style.top = 0f;
            style.right = 0f;
            style.bottom = 0f;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (float.IsNaN(w) || w < 1f || h < 1f)
            {
                return;
            }

            float scale = Mathf.Max(w / Bubbles.PictureWidth, h / Bubbles.PictureHeight);
            var offset = new Vector2((w - Bubbles.PictureWidth * scale) / 2f, (h - Bubbles.PictureHeight * scale) / 2f);
            Painter2D p = context.painter2D;
            for (int i = 0; i < _bubbles.Length; i++)
            {
                _bubbles.At(i, out Vector2 centre, out float radius, out Color color, out float fill, out float rim);
                if (rim <= 0.001f)
                {
                    continue;
                }

                Vector2 at = offset + centre * scale;
                float r = radius * scale;
                p.fillColor = new Color(color.r, color.g, color.b, fill);
                p.BeginPath();
                p.Arc(at, r, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
                p.Fill();

                p.strokeColor = new Color(color.r, color.g, color.b, rim * 0.35f);
                p.lineWidth = Mathf.Max(1f, r * 0.22f);
                p.Stroke();
                p.strokeColor = new Color(color.r, color.g, color.b, rim);
                p.lineWidth = Mathf.Max(1f, r * 0.07f);
                p.Stroke();

                p.fillColor = new Color(1f, 1f, 1f, Mathf.Min(1f, rim * 1.1f));
                p.BeginPath();
                p.Arc(at + new Vector2(-0.38f, -0.38f) * r, r * 0.18f, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
                p.Fill();
            }
        }
    }
}
