using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public enum SpellPhase
    {
        Boil,
        Signs,
        Finale,
        Done,
    }

    public readonly struct SignPoint
    {
        public SignPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }
    }

    public sealed class SignStroke
    {
        private readonly int[] _points;

        public SignStroke(IReadOnlyList<int> points, bool closed, bool round)
        {
            _points = new int[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
            }

            Closed = closed;
            Round = round;
        }

        public IReadOnlyList<int> Points => _points;

        public bool Closed { get; }

        public bool Round { get; }
    }

    public sealed class Sign
    {
        public Sign(IReadOnlyList<SignPoint> points, IReadOnlyList<SignStroke> strokes)
        {
            Points = points;
            Strokes = strokes;
        }

        public IReadOnlyList<SignPoint> Points { get; }

        public IReadOnlyList<SignStroke> Strokes { get; }
    }

    public sealed class Spell
    {
        public const float BoilSeconds = 1.6f;
        public const float PointGain = 0.015f;
        public const float SignGain = 0.05f;
        public const float SignsTop = 0.45f;
        public const float SignsDecay = 0.03f;
        public const float FinaleStart = 0.3f;
        public const float TapGain = 0.05f;
        public const float FinaleDecay = 0.1f;
        public const float FinaleEase = 20f;
        public const float Reach = 0.24f;

        private readonly int[] _colors;
        private readonly List<bool> _lit = new List<bool>();
        private Sign _sign = new Sign(Array.Empty<SignPoint>(), Array.Empty<SignStroke>());
        private float _boiled;
        private float _finaleTime;

        public Spell(IReadOnlyList<int> colors)
        {
            if (colors == null || colors.Count == 0)
            {
                throw new ArgumentException("a spell needs the essences' colors");
            }

            _colors = new int[colors.Count];
            for (int i = 0; i < colors.Count; i++)
            {
                _colors[i] = colors[i];
            }
        }

        public SpellPhase Phase { get; private set; }

        public float Drive { get; private set; }

        public int SignIndex { get; private set; }

        public int SignCount => _colors.Length;

        public int ColorOf(int sign)
        {
            return _colors[sign];
        }

        public IReadOnlyList<SignPoint> Points => _sign.Points;

        public IReadOnlyList<SignStroke> Strokes => _sign.Strokes;

        public bool IsLit(int point)
        {
            return point >= 0 && point < _lit.Count && _lit[point];
        }

        public int LitCount
        {
            get
            {
                int count = 0;
                foreach (bool lit in _lit)
                {
                    count += lit ? 1 : 0;
                }

                return count;
            }
        }

        public int LastLit { get; private set; } = -1;

        public int Taps { get; private set; }

        public void Tick(float dt)
        {
            switch (Phase)
            {
                case SpellPhase.Boil:
                    _boiled += dt;
                    if (_boiled >= BoilSeconds)
                    {
                        Phase = SpellPhase.Signs;
                        StartSign(0);
                    }

                    break;
                case SpellPhase.Signs:
                    Drive = Math.Max(0f, Drive - SignsDecay * dt);
                    break;
                case SpellPhase.Finale:
                    float ease = Math.Max(0f, 1f - _finaleTime / FinaleEase);
                    Drive = Math.Max(0f, Drive - FinaleDecay * ease * dt);
                    _finaleTime += dt;
                    break;
            }
        }

        public bool Trace(float x, float y)
        {
            if (Phase != SpellPhase.Signs)
            {
                return false;
            }

            IReadOnlyList<SignPoint> points = _sign.Points;
            int best = -1;
            float bestDistance = Reach;
            for (int i = 0; i < points.Count; i++)
            {
                if (_lit[i])
                {
                    continue;
                }

                float dx = points[i].X - x;
                float dy = points[i].Y - y;
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            if (best < 0)
            {
                return false;
            }

            _lit[best] = true;
            LastLit = best;
            Drive = Math.Min(SignsTop, Drive + PointGain);
            if (LitCount == points.Count)
            {
                Drive = Math.Min(SignsTop, Drive + SignGain);
                if (SignIndex + 1 < _colors.Length)
                {
                    StartSign(SignIndex + 1);
                }
                else
                {
                    Phase = SpellPhase.Finale;
                    Drive = Math.Max(Drive, FinaleStart);
                }
            }

            return true;
        }

        public bool Tap()
        {
            if (Phase != SpellPhase.Finale)
            {
                return false;
            }

            Taps++;
            Drive = Math.Min(1f, Drive + TapGain);
            if (Drive >= 1f)
            {
                Phase = SpellPhase.Done;
            }

            return true;
        }

        public static Sign SignOf(int color)
        {
            var sign = new SignBuilder();
            switch (color)
            {
                case PuzzleState.Blue:
                    return sign.Stroke(Path(new[] { P(-0.7f, -0.7f), P(0.7f, -0.7f), P(0.7f, 0.7f), P(-0.7f, 0.7f) }, true, 3), true, false).Build();
                case PuzzleState.Yellow:
                    return sign.Stroke(Path(new[] { P(0f, -0.8f), P(0.8f, 0.6f), P(-0.8f, 0.6f) }, true, 3), true, false).Build();
                case PuzzleState.Green:
                    sign.Stroke(Path(new[] { P(0f, -0.8f), P(0f, 0.8f) }, false, 4), false, false);
                    return sign.Stroke(Path(new[] { P(-0.8f, 0f), P(0.8f, 0f) }, false, 4), false, false).Build();
                case PuzzleState.Purple:
                    var outer = new List<SignPoint>();
                    for (int i = 0; i <= 6; i++)
                    {
                        double a = Math.PI * (0.4 + 1.2 * i / 6.0);
                        outer.Add(P((float)(0.75 * Math.Cos(a)), (float)(0.75 * Math.Sin(a))));
                    }

                    var inner = new List<SignPoint> { outer[6] };
                    for (int i = 3; i >= 1; i--)
                    {
                        double a = Math.PI * (0.55 + 0.9 * i / 4.0);
                        inner.Add(P((float)(0.3 + 0.5 * Math.Cos(a)), (float)(0.5 * Math.Sin(a))));
                    }

                    inner.Add(outer[0]);
                    return sign.Stroke(outer, false, true).Stroke(inner, false, true).Build();
                case PuzzleState.Orange:
                    return sign.Stroke(Path(new[] { P(0f, -0.8f), P(0.8f, 0f), P(0f, 0.8f), P(-0.8f, 0f) }, true, 2), true, false).Build();
                default:
                    var circle = new List<SignPoint>();
                    for (int i = 0; i < 12; i++)
                    {
                        double a = Math.PI * 2.0 * i / 12;
                        circle.Add(P((float)(0.75 * Math.Cos(a)), (float)(0.75 * Math.Sin(a))));
                    }

                    return sign.Stroke(circle, true, true).Build();
            }
        }

        private void StartSign(int index)
        {
            SignIndex = index;
            _sign = SignOf(_colors[index]);
            _lit.Clear();
            for (int i = 0; i < _sign.Points.Count; i++)
            {
                _lit.Add(false);
            }
        }

        private static SignPoint P(float x, float y)
        {
            return new SignPoint(x, y);
        }

        private static List<SignPoint> Path(SignPoint[] corners, bool closed, int steps)
        {
            var points = new List<SignPoint>();
            int count = closed ? corners.Length : corners.Length - 1;
            for (int i = 0; i < count; i++)
            {
                SignPoint a = corners[i];
                SignPoint b = corners[(i + 1) % corners.Length];
                for (int k = 0; k < steps; k++)
                {
                    float t = (float)k / steps;
                    points.Add(P(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
                }
            }

            if (!closed)
            {
                points.Add(corners[corners.Length - 1]);
            }

            return points;
        }

        private sealed class SignBuilder
        {
            private readonly List<SignPoint> _points = new List<SignPoint>();
            private readonly List<SignStroke> _strokes = new List<SignStroke>();

            public SignBuilder Stroke(IReadOnlyList<SignPoint> points, bool closed, bool round)
            {
                int[] places = new int[points.Count];
                for (int i = 0; i < points.Count; i++)
                {
                    places[i] = PlaceOf(points[i]);
                }

                _strokes.Add(new SignStroke(places, closed, round));
                return this;
            }

            public Sign Build()
            {
                return new Sign(_points.ToArray(), _strokes.ToArray());
            }

            private int PlaceOf(SignPoint point)
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    if (Math.Abs(_points[i].X - point.X) < 0.001f && Math.Abs(_points[i].Y - point.Y) < 0.001f)
                    {
                        return i;
                    }
                }

                _points.Add(point);
                return _points.Count - 1;
            }
        }
    }
}
