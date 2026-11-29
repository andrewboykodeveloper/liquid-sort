using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public readonly struct BoxU
    {
        public BoxU(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }

        public float Y { get; }

        public float Width { get; }

        public float Height { get; }

        public float Right => X + Width;

        public float Bottom => Y + Height;
    }

    public readonly struct VesselFit
    {
        public const float Below = 0.142f;
        public const float Over = 0.209f;

        private const float Wall = 0.07f;
        private const float Line = 0.042f;
        private const float RimHalfHeight = 0.09f;
        private const float RimOver = 0.06f;

        public VesselFit(Vessel vessel, float half, float height, float high)
        {
            Vessel = vessel;
            Half = half;
            Height = height;
            High = high;
        }

        public Vessel Vessel { get; }

        public float Half { get; }

        public float Height { get; }

        public float High { get; }

        public static VesselFit Of(LiquidShape shape)
        {
            float handles = shape.Vessel == Vessel.Cauldron ? 0.14f : 0f;
            float half = Math.Max(shape.HalfWidth + Wall + Line + handles, shape.NeckHalfWidth + Wall + Line + RimOver + 0.12f) + 0.04f;
            return new VesselFit(shape.Vessel, half, shape.Rim + RimHalfHeight + Line + 0.05f, shape.Rim + Over);
        }
    }

    public sealed class FieldPlace
    {
        public FieldPlace(int index, int row, int column, float centerX, float floor, float rootY, BoxU place, BoxU paint, BoxU hit)
        {
            Index = index;
            Row = row;
            Column = column;
            CenterX = centerX;
            Floor = floor;
            RootY = rootY;
            Place = place;
            Paint = paint;
            Hit = hit;
        }

        public int Index { get; }

        public int Row { get; }

        public int Column { get; }

        public float CenterX { get; }

        public float Floor { get; }

        public float RootY { get; }

        public BoxU Place { get; }

        public BoxU Paint { get; }

        public BoxU Hit { get; }
    }

    public sealed class FieldLayout
    {
        private const float RegularHeight = 780f;
        private const float CompactHeight = 640f;
        private const float Margin = 16f;
        private const float EdgeGap = 8f;
        private const float VesselGap = 6f;
        private const float MinimumHit = 48f;

        private FieldLayout(bool compact, float scale, IReadOnlyList<float> shelves, BoxU motion, IReadOnlyList<FieldPlace> places)
        {
            Compact = compact;
            Scale = scale;
            Shelves = shelves;
            Motion = motion;
            Places = places;
        }

        public bool Compact { get; }

        public float Scale { get; }

        public IReadOnlyList<float> Shelves { get; }

        public BoxU Motion { get; }

        public IReadOnlyList<FieldPlace> Places { get; }

        public static FieldLayout Of(IReadOnlyList<VesselFit> vessels, float width, float height, bool extra)
        {
            (int Row, int Column)[] slots = Slots(vessels, extra, out int columns, out int rows);
            if (slots == null)
            {
                return null;
            }

            bool compact = height < RegularHeight;
            float shift = (height - (compact ? CompactHeight : RegularHeight)) / 2f;
            float[] shelves = rows == 1
                ? new[] { (compact ? 486f : 552f) + shift }
                : compact ? new[] { 384f + shift, 516f + shift } : new[] { 472f + shift, 614f + shift };

            float tallest = 0f;
            foreach (VesselFit v in vessels)
            {
                tallest = Math.Max(tallest, v.High + VesselFit.Below);
            }

            float scale = (rows == 1 ? 148f : compact ? 104f : 120f) / tallest;
            float spacing = (width - Margin * 2f) / columns;
            float[] centers = new float[vessels.Count];
            for (int i = 0; i < vessels.Count; i++)
            {
                centers[i] = Margin + (slots[i].Column + 0.5f) * spacing;
                scale = Math.Min(scale, Math.Min((centers[i] - EdgeGap) / vessels[i].Half, (width - EdgeGap - centers[i]) / vessels[i].Half));
            }

            for (int i = 0; i < vessels.Count; i++)
            {
                for (int j = i + 1; j < vessels.Count; j++)
                {
                    if (slots[i].Row == slots[j].Row)
                    {
                        scale = Math.Min(scale, (Math.Abs(centers[i] - centers[j]) - VesselGap) / (vessels[i].Half + vessels[j].Half));
                    }
                }
            }

            var places = new FieldPlace[vessels.Count];
            for (int i = 0; i < vessels.Count; i++)
            {
                VesselFit v = vessels[i];
                float floor = shelves[slots[i].Row];
                float root = floor - 0.112f * scale;
                var place = new BoxU(centers[i] - v.Half * scale, floor - v.Height * scale, 2f * v.Half * scale, v.Height * scale);
                var paint = new BoxU(centers[i] - v.Half * scale, root - v.High * scale, 2f * v.Half * scale, (v.High + VesselFit.Below) * scale);
                float hitWidth = Math.Max(MinimumHit, paint.Width);
                float hitHeight = Math.Max(MinimumHit, paint.Height);
                var hit = new BoxU(centers[i] - hitWidth / 2f, paint.Y + paint.Height / 2f - hitHeight / 2f, hitWidth, hitHeight);
                places[i] = new FieldPlace(i, slots[i].Row, slots[i].Column, centers[i], floor, root, place, paint, hit);
            }

            BoxU motion = compact
                ? new BoxU(EdgeGap, 188f, width - EdgeGap * 2f, height - 116f - 188f)
                : new BoxU(EdgeGap, 252f, width - EdgeGap * 2f, height - 152f - 252f);
            return new FieldLayout(compact, scale, shelves, motion, places);
        }

        private static (int Row, int Column)[] Slots(IReadOnlyList<VesselFit> vessels, bool extra, out int columns, out int rows)
        {
            columns = 0;
            rows = 0;
            int bases = vessels.Count - (extra ? 1 : 0);
            if (extra && !Shelf(vessels[vessels.Count - 1]))
            {
                return null;
            }

            if (bases == 4 && ShelfUpTo(vessels, 3) && vessels[3].Vessel == Vessel.Vial)
            {
                columns = extra ? 5 : 4;
                rows = 1;
                return extra
                    ? new[] { (0, 0), (0, 1), (0, 2), (0, 4), (0, 3) }
                    : new[] { (0, 0), (0, 1), (0, 2), (0, 3) };
            }

            if (bases == 5 && ShelfUpTo(vessels, 3) && vessels[3].Vessel == Vessel.Cauldron && vessels[4].Vessel == Vessel.Vial)
            {
                columns = 4;
                rows = 2;
                return extra
                    ? new[] { (0, 0), (0, 1), (0, 2), (1, 2), (0, 3), (1, 1) }
                    : new[] { (0, 0), (0, 1), (0, 2), (1, 2), (0, 3) };
            }

            if (bases == 8 && ShelfUpTo(vessels, 5) && vessels[5].Vessel == Vessel.Cauldron && vessels[6].Vessel == Vessel.Vial && vessels[7].Vessel == Vessel.Vial)
            {
                columns = extra ? 5 : 4;
                rows = 2;
                int last = columns - 1;
                return extra
                    ? new[] { (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2), (0, last), (1, last), (0, 3) }
                    : new[] { (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2), (0, last), (1, last) };
            }

            return null;
        }

        private static bool ShelfUpTo(IReadOnlyList<VesselFit> vessels, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!Shelf(vessels[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Shelf(VesselFit v)
        {
            return v.Vessel == Vessel.Flask || v.Vessel == Vessel.Pear;
        }
    }
}
