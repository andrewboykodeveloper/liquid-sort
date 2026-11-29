using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public readonly struct P2
    {
        public P2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }

        public static float Dot(P2 a, P2 b)
        {
            return a.X * b.X + a.Y * b.Y;
        }

        public override string ToString()
        {
            return $"({X:F3}, {Y:F3})";
        }
    }

    public enum Vessel
    {
        Flask,
        Vial,
        Cauldron,
        Pear,
    }

    public sealed class LiquidShape
    {
        public const float PortionSize = 0.58f;
        private const int ArcSegments = 20;
        private const int ShoulderSegments = 10;
        private const int EggSegments = 28;

        private readonly List<List<P2>> _parts = new List<List<P2>>();

        public LiquidShape(int capacity, Vessel vessel = Vessel.Flask)
        {
            Capacity = capacity;
            Vessel = vessel;
            var p = Profile.Of(vessel);
            HalfWidth = p.HalfWidth;
            NeckHalfWidth = p.Opening;
            if (p.Egg)
            {
                float low = 0.4f;
                float high = 12f;
                for (int i = 0; i < 40; i++)
                {
                    float mid = (low + high) / 2f;
                    List<P2> probe = Egg(p, mid);
                    if (Area(Clip(probe, Up(0f, true), p.Fill * mid, true)) < capacity * PortionArea)
                    {
                        low = mid;
                    }
                    else
                    {
                        high = mid;
                    }
                }

                List<P2> egg = Egg(p, high);
                Top = egg[egg.Count / 2].Y;
                Rim = Top + p.Neck;
                _parts.Add(egg);
                _parts.Add(new List<P2> { new P2(-p.Opening, Top), new P2(p.Opening, Top), new P2(p.Opening, Rim), new P2(-p.Opening, Rim) });
                FullHeight = LevelFor(capacity, Up(0f, true));
                return;
            }

            float bottom = (float)Math.PI * p.HalfWidth * p.Bottom / 2f;
            float shoulder = Area(Shoulder(p, 0f, p.Fill, true));
            float straight = Math.Max(0f, (capacity * PortionArea - bottom - shoulder) / (2f * p.HalfWidth));
            Top = p.Bottom + straight + p.Shoulder;
            Rim = Top + p.Neck;

            var body = new List<P2>();
            for (int i = 0; i <= ArcSegments; i++)
            {
                double a = Math.PI + Math.PI * i / ArcSegments;
                body.Add(new P2((float)(p.HalfWidth * Math.Cos(a)), (float)(p.Bottom + p.Bottom * Math.Sin(a))));
            }

            List<P2> right = Shoulder(p, p.Bottom + straight, 1f, false);
            body.AddRange(right);
            for (int i = right.Count - 1; i >= 0; i--)
            {
                body.Add(new P2(-right[i].X, right[i].Y));
            }

            _parts.Add(body);
            if (p.Neck > 0f)
            {
                _parts.Add(new List<P2> { new P2(-p.Opening, Top), new P2(p.Opening, Top), new P2(p.Opening, Rim), new P2(-p.Opening, Rim) });
            }

            FullHeight = LevelFor(capacity, Up(0f, true));
        }

        public int Capacity { get; }

        public Vessel Vessel { get; }

        public float PortionArea => PortionSize;

        public float FullHeight { get; }

        public float Top { get; }

        public float Rim { get; }

        public float HalfWidth { get; }

        public float NeckHalfWidth { get; }

        public IReadOnlyList<List<P2>> Parts => _parts;

        public P2 MouthLeft => new P2(-NeckHalfWidth, Rim);

        public P2 MouthRight => new P2(NeckHalfWidth, Rim);

        public static P2 Up(float degrees, bool toRight)
        {
            float t = degrees * (float)Math.PI / 180f;
            return new P2(toRight ? -(float)Math.Sin(t) : (float)Math.Sin(t), (float)Math.Cos(t));
        }

        public float LevelFor(float portions, P2 up)
        {
            (float low, float high) = Extent(up);
            float area = portions * PortionArea;
            if (area <= 0f)
            {
                return low;
            }

            for (int i = 0; i < 40; i++)
            {
                float mid = (low + high) / 2f;
                if (AreaBelow(up, mid) < area)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            return (low + high) / 2f;
        }

        public List<List<P2>> Band(float low, float high, P2 up)
        {
            var result = new List<List<P2>>();
            foreach (List<P2> part in _parts)
            {
                List<P2> piece = Clip(Clip(part, up, high, true), up, low, false);
                if (piece.Count >= 3 && Area(piece) > 1e-6f)
                {
                    result.Add(piece);
                }
            }

            return result;
        }

        public float LipAngle(float portions, bool toRight, float maxDegrees = 115f)
        {
            if (portions <= 0f)
            {
                return maxDegrees;
            }

            float low = 0f;
            float high = maxDegrees;
            P2 mouth = toRight ? MouthRight : MouthLeft;
            for (int i = 0; i < 30; i++)
            {
                float mid = (low + high) / 2f;
                P2 up = Up(mid, toRight);
                if (P2.Dot(mouth, up) > LevelFor(portions, up))
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            return high;
        }

        public static float Area(List<P2> polygon)
        {
            float sum = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                P2 a = polygon[i];
                P2 b = polygon[(i + 1) % polygon.Count];
                sum += a.X * b.Y - b.X * a.Y;
            }

            return Math.Abs(sum) / 2f;
        }

        public static float Area(List<List<P2>> parts)
        {
            float sum = 0f;
            foreach (List<P2> part in parts)
            {
                sum += Area(part);
            }

            return sum;
        }

        public static P2 Centroid(List<P2> polygon)
        {
            float x = 0f, y = 0f, area = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                P2 a = polygon[i];
                P2 b = polygon[(i + 1) % polygon.Count];
                float cross = a.X * b.Y - b.X * a.Y;
                area += cross;
                x += (a.X + b.X) * cross;
                y += (a.Y + b.Y) * cross;
            }

            if (Math.Abs(area) < 1e-6f)
            {
                return polygon.Count > 0 ? polygon[0] : new P2(0f, 0f);
            }

            return new P2(x / (3f * area), y / (3f * area));
        }

        public static P2 Centroid(List<List<P2>> parts)
        {
            float x = 0f, y = 0f, total = 0f;
            foreach (List<P2> part in parts)
            {
                float a = Area(part);
                P2 c = Centroid(part);
                x += c.X * a;
                y += c.Y * a;
                total += a;
            }

            return total > 1e-6f ? new P2(x / total, y / total) : parts.Count > 0 && parts[0].Count > 0 ? parts[0][0] : new P2(0f, 0f);
        }

        private float AreaBelow(P2 up, float level)
        {
            float sum = 0f;
            foreach (List<P2> part in _parts)
            {
                sum += Area(Clip(part, up, level, true));
            }

            return sum;
        }

        private (float Low, float High) Extent(P2 up)
        {
            float low = float.MaxValue;
            float high = float.MinValue;
            foreach (List<P2> part in _parts)
            {
                foreach (P2 p in part)
                {
                    float d = P2.Dot(p, up);
                    low = Math.Min(low, d);
                    high = Math.Max(high, d);
                }
            }

            return (low, high);
        }

        private static List<P2> Egg(Profile p, float height)
        {
            float waist = height * p.Waist;
            float above = height - waist;
            float cut = waist + above * (float)Math.Pow(1f - Math.Pow(p.Opening / p.HalfWidth, p.Round), 1f / p.Round);
            var right = new List<P2>();
            for (int i = 0; i <= EggSegments; i++)
            {
                float t = 0.5f - 0.5f * (float)Math.Cos(Math.PI * i / EggSegments);
                float y = cut * t;
                float u = y < waist ? (waist - y) / waist : (y - waist) / above;
                float w = p.HalfWidth * (float)Math.Pow(Math.Max(0f, 1f - Math.Pow(Math.Min(1f, u), p.Round)), 1f / p.Round);
                right.Add(new P2(Math.Max(w, i == EggSegments ? p.Opening : 0f), y));
            }

            var egg = new List<P2>(right);
            for (int i = right.Count - 1; i >= 1; i--)
            {
                egg.Add(new P2(-right[i].X, right[i].Y));
            }

            return egg;
        }

        private static List<P2> Shoulder(Profile p, float y0, float share, bool closed)
        {
            var points = new List<P2>();
            int steps = Math.Max(1, (int)Math.Ceiling(ShoulderSegments * share));
            for (int i = 0; i <= steps; i++)
            {
                float u = share * i / steps;
                float x = p.Opening + (p.HalfWidth - p.Opening) * (float)Math.Sqrt(Math.Max(0f, 1f - u * u));
                points.Add(new P2(x, y0 + p.Shoulder * u));
            }

            if (closed)
            {
                P2 top = points[points.Count - 1];
                var both = new List<P2>(points);
                both.Add(new P2(-top.X, top.Y));
                for (int i = points.Count - 2; i >= 0; i--)
                {
                    both.Add(new P2(-points[i].X, points[i].Y));
                }

                return both;
            }

            return points;
        }

        private static List<P2> Clip(IReadOnlyList<P2> polygon, P2 up, float level, bool below)
        {
            var result = new List<P2>(polygon.Count + 2);
            for (int i = 0; i < polygon.Count; i++)
            {
                P2 a = polygon[i];
                P2 b = polygon[(i + 1) % polygon.Count];
                float da = P2.Dot(a, up) - level;
                float db = P2.Dot(b, up) - level;
                bool aIn = below ? da <= 0f : da >= 0f;
                bool bIn = below ? db <= 0f : db >= 0f;
                if (aIn)
                {
                    result.Add(a);
                }

                if (aIn != bIn)
                {
                    float t = da / (da - db);
                    result.Add(new P2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
                }
            }

            return result;
        }

        private readonly struct Profile
        {
            private Profile(float halfWidth, float opening, float neck, float fill, bool egg, float waist, float round, float bottom, float shoulder)
            {
                HalfWidth = halfWidth;
                Opening = opening;
                Neck = neck;
                Fill = fill;
                Egg = egg;
                Waist = waist;
                Round = round;
                Bottom = bottom;
                Shoulder = shoulder;
            }

            public bool Egg { get; }

            public float Waist { get; }

            public float Round { get; }

            public float HalfWidth { get; }

            public float Bottom { get; }

            public float Shoulder { get; }

            public float Opening { get; }

            public float Neck { get; }

            public float Fill { get; }

            public static Profile Of(Vessel vessel)
            {
                switch (vessel)
                {
                    case Vessel.Vial:
                        return new Profile(0.66f, 0.17f, 0.52f, 0.86f, true, 0.46f, 2f, 0f, 0f);
                    case Vessel.Cauldron:
                        return new Profile(0.7f, 0.6f, 0f, 0.25f, false, 0f, 0f, 0.46f, 0.16f);
                    case Vessel.Pear:
                        return new Profile(0.66f, 0.18f, 0.48f, 0.8f, true, 0.32f, 2f, 0f, 0f);
                    default:
                        return new Profile(0.62f, 0.2f, 0.42f, 0.82f, true, 0.4f, 2.3f, 0f, 0f);
                }
            }
        }
    }
}
