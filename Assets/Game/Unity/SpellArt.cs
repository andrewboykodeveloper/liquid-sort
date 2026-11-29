using System.Collections.Generic;
using LiquidSort.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public static class SpellArt
    {
        private static readonly Color Glass = new Color(0.09f, 0.05f, 0.03f, 0.86f);
        private static readonly Color Rim = new Color(0.91f, 0.69f, 0.29f, 1f);
        private static readonly Color RimDark = new Color(0.32f, 0.18f, 0.07f, 1f);
        private static readonly Color Coal = new Color(0.86f, 0.25f, 0.06f, 1f);
        private static readonly Color Flame = new Color(1f, 0.55f, 0.12f, 1f);
        private static readonly Color Amber = new Color(1f, 0.8f, 0.3f, 1f);
        private static readonly Color WhiteHeat = new Color(1f, 0.97f, 0.82f, 1f);
        private static readonly Color BulbCold = new Color(0.62f, 0.16f, 0.05f, 1f);
        private static readonly Color BulbHot = new Color(1f, 0.62f, 0.2f, 1f);

        public static Color Fade(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        }

        public static int Segments(SignStroke stroke)
        {
            return stroke.Closed ? stroke.Points.Count : stroke.Points.Count - 1;
        }

        public static Vector2 At(IReadOnlyList<SignPoint> points, SignStroke stroke, int k, Vector2 center, float half)
        {
            int n = stroke.Points.Count;
            k = stroke.Closed ? ((k % n) + n) % n : Mathf.Clamp(k, 0, n - 1);
            SignPoint point = points[stroke.Points[k]];
            return center + new Vector2(point.X, point.Y) * half;
        }

        public static void Line(Painter2D p, IReadOnlyList<SignPoint> points, IReadOnlyList<SignStroke> strokes, Vector2 center, float half, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            foreach (SignStroke stroke in strokes)
            {
                p.BeginPath();
                p.MoveTo(At(points, stroke, 0, center, half));
                int segments = Segments(stroke);
                for (int i = 0; i < segments; i++)
                {
                    SegmentTo(p, points, stroke, i, center, half);
                }

                p.Stroke();
            }
        }

        public static void Segment(Painter2D p, IReadOnlyList<SignPoint> points, SignStroke stroke, int i, Vector2 center, float half, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(At(points, stroke, i, center, half));
            SegmentTo(p, points, stroke, i, center, half);
            p.Stroke();
        }

        public static void Disc(Painter2D p, Vector2 at, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(at, radius, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            p.ClosePath();
            p.Fill();
        }

        public static void Ring(Painter2D p, Vector2 at, float radius, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(at, radius, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            p.Stroke();
        }

        public static void Gauge(Painter2D p, float width, float height, float level, float heat, float clock)
        {
            const float half = 30f;
            const float bulbRadius = 56f;
            const float inset = 8f;
            level = Mathf.Clamp01(level);
            float cx = width / 2f;
            var bulb = new Vector2(cx, height - bulbRadius - 6f);
            float top = half + 6f;
            float joint = Mathf.Sqrt(bulbRadius * bulbRadius - half * half);
            float foot = bulb.y - joint;
            float from = Mathf.Atan2(-joint, half) * Mathf.Rad2Deg;
            float to = 180f - from;
            if (foot <= top)
            {
                return;
            }

            p.fillColor = Glass;
            Outline(p, cx, half, top, foot, bulb, bulbRadius, from, to, true);
            p.Fill();

            float span = foot - top;
            float levelY = Mathf.Lerp(foot, top, level);
            const int bands = 48;
            for (int k = 0; k < bands; k++)
            {
                float y1 = foot - k * span / bands;
                float y0 = foot - (k + 1) * span / bands;
                if (y1 <= levelY)
                {
                    break;
                }

                y0 = Mathf.Max(y0, levelY);
                p.fillColor = Heat((foot - (y0 + y1) / 2f) / span);
                Rect(p, cx - half + inset, y0 - 0.5f, cx + half - inset, y1 + 0.5f);
            }

            p.fillColor = Heat(0f);
            Rect(p, cx - half + inset, foot - 0.5f, cx + half - inset, bulb.y);
            if (level >= 0.999f)
            {
                Disc(p, new Vector2(cx, top), half - inset, Heat(1f));
            }

            Disc(p, bulb, bulbRadius - inset, Color.Lerp(BulbCold, BulbHot, Mathf.Clamp01(heat)));
            Disc(p, bulb + new Vector2(-18f, -18f), 13f, new Color(1f, 1f, 1f, 0.32f));

            float column = foot - levelY;
            if (column > 24f)
            {
                for (int i = 0; i < 6; i++)
                {
                    float rise = (clock * (60f + 13f * i) + i * 97f) % column;
                    float x = cx + Mathf.Sin(clock * 2.3f + i * 1.7f) * (half - inset - 7f) * 0.7f;
                    Disc(p, new Vector2(x, foot - rise), 3.5f + i % 3, new Color(1f, 1f, 1f, 0.35f));
                }
            }

            if (level > 0.01f && level < 0.999f)
            {
                p.strokeColor = new Color(1f, 1f, 1f, 0.75f);
                p.lineWidth = 4f;
                p.BeginPath();
                p.MoveTo(new Vector2(cx - half + inset, levelY));
                p.LineTo(new Vector2(cx + half - inset, levelY));
                p.Stroke();
            }

            p.strokeColor = new Color(1f, 1f, 1f, 0.18f);
            p.lineWidth = 6f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(cx - half + inset + 6f, top));
            p.LineTo(new Vector2(cx - half + inset + 6f, foot));
            p.Stroke();
            p.strokeColor = Rim;
            p.lineWidth = 4f;
            for (int k = 1; k < 5; k++)
            {
                float y = Mathf.Lerp(foot, top, k / 5f);
                p.BeginPath();
                p.MoveTo(new Vector2(cx - half - 18f, y));
                p.LineTo(new Vector2(cx - half - 4f, y));
                p.Stroke();
            }

            p.lineJoin = LineJoin.Round;
            p.strokeColor = RimDark;
            p.lineWidth = 11f;
            Outline(p, cx, half, top, foot, bulb, bulbRadius, from, to, false);
            p.Stroke();
            p.strokeColor = Rim;
            p.lineWidth = 6f;
            Outline(p, cx, half, top, foot, bulb, bulbRadius, from, to, false);
            p.Stroke();
        }

        private static Color Heat(float f)
        {
            if (f < 0.4f)
            {
                return Color.Lerp(Coal, Flame, f / 0.4f);
            }

            return f < 0.75f ? Color.Lerp(Flame, Amber, (f - 0.4f) / 0.35f) : Color.Lerp(Amber, WhiteHeat, (f - 0.75f) / 0.25f);
        }

        private static void Outline(Painter2D p, float cx, float half, float top, float foot, Vector2 bulb, float bulbRadius, float from, float to, bool close)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(cx - half, foot));
            p.LineTo(new Vector2(cx - half, top));
            p.Arc(new Vector2(cx, top), half, new Angle(180f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            p.LineTo(new Vector2(cx + half, foot));
            p.Arc(bulb, bulbRadius, new Angle(from, AngleUnit.Degree), new Angle(to, AngleUnit.Degree));
            if (close)
            {
                p.ClosePath();
            }
        }

        private static void Rect(Painter2D p, float x0, float y0, float x1, float y1)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x0, y0));
            p.LineTo(new Vector2(x1, y0));
            p.LineTo(new Vector2(x1, y1));
            p.LineTo(new Vector2(x0, y1));
            p.ClosePath();
            p.Fill();
        }

        private static void SegmentTo(Painter2D p, IReadOnlyList<SignPoint> points, SignStroke stroke, int i, Vector2 center, float half)
        {
            Vector2 b = At(points, stroke, i + 1, center, half);
            if (!stroke.Round)
            {
                p.LineTo(b);
                return;
            }

            Vector2 a = At(points, stroke, i, center, half);
            Vector2 before = At(points, stroke, i - 1, center, half);
            Vector2 after = At(points, stroke, i + 2, center, half);
            p.BezierCurveTo(a + (b - before) / 6f, b - (after - a) / 6f, b);
        }
    }
}
