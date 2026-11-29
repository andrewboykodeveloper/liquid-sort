using System;
using System.Collections.Generic;

namespace LiquidSort.Core
{
    public sealed class PotionLayoutSpec
    {
        public PotionLayoutSpec(float baseRoom, float ceiling, float slotRoom, float hitSide, float hitOver, float hitUnder, float labelHeight, float motionBottom)
            : this(baseRoom, ceiling, slotRoom, hitSide, hitOver, hitUnder, labelHeight, motionBottom, 184f, 178f, 4f)
        {
        }

        public PotionLayoutSpec(float baseRoom, float ceiling, float slotRoom, float hitSide, float hitOver, float hitUnder, float labelHeight, float motionBottom, float cardBottom, float motionTop, float outlinePad)
            : this(baseRoom, ceiling, slotRoom, hitSide, hitOver, hitUnder, labelHeight, motionBottom, cardBottom, motionTop, outlinePad, 6.1f, 0f, 0f, 0f)
        {
        }

        public PotionLayoutSpec(float baseRoom, float ceiling, float slotRoom, float hitSide, float hitOver, float hitUnder, float labelHeight, float motionBottom, float cardBottom, float motionTop, float outlinePad, float reach, float touchExtra, float touchMin, float hitWidthMin)
        {
            BaseRoom = baseRoom;
            Ceiling = ceiling;
            SlotRoom = slotRoom;
            HitSide = hitSide;
            HitOver = hitOver;
            HitUnder = hitUnder;
            LabelHeight = labelHeight;
            MotionBottom = motionBottom;
            CardBottom = cardBottom;
            MotionTop = motionTop;
            OutlinePad = outlinePad;
            Reach = reach;
            TouchExtra = touchExtra;
            TouchMin = touchMin;
            HitWidthMin = hitWidthMin;
        }

        public static PotionLayoutSpec First => new PotionLayoutSpec(190f, 46f, 18f, 4f, 6f, 7f, 26f, 177f);

        public static PotionLayoutSpec Second => new PotionLayoutSpec(190f, 39f, 14f, 3f, 5f, 8f, 26f, 177f);

        public static PotionLayoutSpec Third => new PotionLayoutSpec(190f, 34f, 13f, 3f, 10.83f, 8f, 26f, 178f, 274f, 265f, 3f);

        public static PotionLayoutSpec Order => new PotionLayoutSpec(188f, 39f, 13f, 2.5f, 0f, 9f, 0f, 178f, 252f, 236f, 3f, 6.25f, 14f, 52f, 50f);

        public float BaseRoom { get; }

        public float Ceiling { get; }

        public float SlotRoom { get; }

        public float HitSide { get; }

        public float HitOver { get; }

        public float HitUnder { get; }

        public float LabelHeight { get; }

        public float MotionBottom { get; }

        public float CardBottom { get; }

        public float MotionTop { get; }

        public float OutlinePad { get; }

        public float Reach { get; }

        public float TouchExtra { get; }

        public float TouchMin { get; }

        public float HitWidthMin { get; }
    }

    public sealed class PotionLayout
    {
        private const float Margin = 16f;

        private const float SidePad = 0.152f;
        private const float NeckPad = 0.292f;
        private const float Handles = 0.14f;
        private const float Over = 0.209f;
        private const float Below = 0.142f;

        private const float LabelGap = 13f;
        private const float PointerWidth = 26f;
        private const float PointerHeight = 18f;
        private const float PointerOver = 26f;
        private const float MotionSide = 8f;

        private PotionLayout(float width, float height, float baseLine, float slot, float scale, BoxU motion, float[] centers, BoxU[] vessels, BoxU[] outlines, BoxU[] hits, BoxU[] labels, BoxU[] pointers)
        {
            Width = width;
            Height = height;
            Base = baseLine;
            Slot = slot;
            Scale = scale;
            Motion = motion;
            Centers = centers;
            Vessels = vessels;
            Outlines = outlines;
            Hits = hits;
            Labels = labels;
            Pointers = pointers;
        }

        public float Width { get; }

        public float Height { get; }

        public float Base { get; }

        public float Slot { get; }

        public float Scale { get; }

        public BoxU Motion { get; }

        public IReadOnlyList<float> Centers { get; }

        public IReadOnlyList<BoxU> Vessels { get; }

        public IReadOnlyList<BoxU> Outlines { get; }

        public IReadOnlyList<BoxU> Hits { get; }

        public IReadOnlyList<BoxU> Labels { get; }

        public IReadOnlyList<BoxU> Pointers { get; }

        public static PotionLayout Of(IReadOnlyList<LiquidShape> shapes, float width, float height)
        {
            return Of(shapes, width, height, PotionLayoutSpec.First);
        }

        public static PotionLayout Of(IReadOnlyList<LiquidShape> shapes, float width, float height, PotionLayoutSpec spec)
        {
            int count = shapes.Count;
            float baseLine = height - spec.BaseRoom;
            float slot = (width - 2f * Margin) / count;
            float widest = 0f;
            foreach (LiquidShape shape in shapes)
            {
                widest = Math.Max(widest, Half(shape));
            }

            float scale = Math.Min(spec.Ceiling, Math.Min((slot - spec.SlotRoom) / (2f * widest), (baseLine - spec.CardBottom) / spec.Reach));
            float[] centers = new float[count];
            var vessels = new BoxU[count];
            var outlines = new BoxU[count];
            var hits = new BoxU[count];
            var labels = new BoxU[count];
            var pointers = new BoxU[count];
            for (int i = 0; i < count; i++)
            {
                float half = Half(shapes[i]);
                float rim = shapes[i].Rim;
                float cx = Margin + slot * (i + 0.5f);
                var vessel = new BoxU(cx - half * scale, baseLine - (rim + Over) * scale, 2f * half * scale, (rim + Over + Below) * scale);
                centers[i] = cx;
                vessels[i] = vessel;
                float pad = spec.OutlinePad;
                outlines[i] = new BoxU(vessel.X - pad, vessel.Y - pad, vessel.Width + 2f * pad, vessel.Height + 2f * pad);
                if (spec.TouchExtra > 0f)
                {
                    float touch = Math.Max(spec.TouchMin, vessel.Height + spec.TouchExtra);
                    float wide = Math.Max(spec.HitWidthMin, slot - 2f * spec.HitSide);
                    hits[i] = new BoxU(cx - wide / 2f, baseLine + spec.HitUnder - touch, wide, touch);
                }
                else
                {
                    float top = vessel.Y - spec.HitOver;
                    hits[i] = new BoxU(Margin + slot * i + spec.HitSide, top, slot - 2f * spec.HitSide, baseLine + spec.HitUnder - top);
                }
                labels[i] = new BoxU(Margin + slot * i, baseLine + LabelGap, slot, spec.LabelHeight);
                pointers[i] = new BoxU(cx - PointerWidth / 2f, vessel.Y - PointerOver, PointerWidth, PointerHeight);
            }

            var motion = new BoxU(MotionSide, spec.MotionTop, width - 2f * MotionSide, height - spec.MotionBottom - spec.MotionTop);
            return new PotionLayout(width, height, baseLine, slot, scale, motion, centers, vessels, outlines, hits, labels, pointers);
        }

        private static float Half(LiquidShape shape)
        {
            float handles = shape.Vessel == Vessel.Cauldron ? Handles : 0f;
            return Math.Max(shape.HalfWidth + SidePad + handles, shape.NeckHalfWidth + NeckPad);
        }
    }
}
