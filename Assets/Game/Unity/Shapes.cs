using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LiquidSort.Core;
using UnityEngine;

namespace LiquidSort.Unity
{
    public static class Shapes
    {
        public const float Wall = 0.07f;
        public const float Line = 0.042f;
        public const float RimHalfHeight = 0.09f;
        public const float RimOver = 0.06f;
        public const float PixelsPerUnit = 200f;

        public static bool Drawing(Palette palette)
        {
            foreach (Task<Color[]> pixels in palette.GlassAhead.Values)
            {
                if (!pixels.IsCompleted)
                {
                    return true;
                }
            }

            return false;
        }

        public static void DrawAhead(LiquidShape shape, Palette palette, bool mixer = false, bool vial = false)
        {
            Start(BackKey(shape, mixer), palette, GlassBackShade(shape, palette, mixer), HalfWidthOf(shape), GlassBottom, GlassTop(shape));
            Start(FrontKey(shape, mixer, vial), palette, GlassFrontShade(shape, palette, mixer, vial), HalfWidthOf(shape), GlassBottom, GlassTop(shape));
        }

        public static float HalfWidthOf(LiquidShape shape)
        {
            float handles = shape.Vessel == Vessel.Cauldron ? 0.14f : 0f;
            return Math.Max(shape.HalfWidth + Wall + Line + handles, shape.NeckHalfWidth + Wall + Line + RimOver + 0.12f) + 0.04f;
        }

        public static Sprite GlassBack(LiquidShape shape, Palette palette, bool mixer = false)
        {
            return Raster(HalfWidthOf(shape), GlassBottom, GlassTop(shape), GlassBackShade(shape, palette, mixer), PixelsPerUnit, default, BackKey(shape, mixer), palette);
        }

        private static Func<float, float, float, Color> GlassBackShade(LiquidShape shape, Palette palette, bool mixer)
        {
            Color tint = mixer ? palette.Iron : palette.Glass;
            Color tintShade = mixer ? palette.IronShade : palette.GlassShade;
            Color wall = mixer ? Color.Lerp(palette.Iron, Color.white, 0.18f) : Color.Lerp(palette.Glass, Color.white, 0.5f);

            Color edge = mixer ? Color.Lerp(palette.IronShade, palette.Outline, 0.5f) : Color.Lerp(tintShade, palette.Outline, 0.35f);
            float edgeAlpha = mixer ? 1f : 0.8f;

            float clear = mixer ? 1f : 0.16f;
            float thick = mixer ? 1f : 0.62f;
            var light = Color.Lerp(palette.Glass, Color.white, 0.55f);
            float thickness = Math.Max(0.08f, shape.HalfWidth * 0.42f);
            return (x, y, px) =>
            {
                float d = Inside(shape, x, y);
                float cut = y > shape.Rim ? Cover(shape.Rim + 0.03f - y, px) : 1f;
                float inside = Cover(-Math.Max(d, y - shape.Rim), px);
                float outerWall = Cover(Wall - d, px) * cut;
                float outerLine = Cover(Wall + Line - d, px) * cut;
                float across = Mathf.SmoothStep(0f, 1f, (x / Math.Max(0.1f, shape.HalfWidth) + 0.2f) * 0.9f);
                float deep = Mathf.Clamp01(1f - y / Math.Max(0.4f, shape.Top)) * 0.25f;
                var glass = Color.Lerp(tint, tintShade, Mathf.Clamp01(across * 0.85f + deep));
                if (mixer)
                {
                    return Over(Over(new Color(edge.r, edge.g, edge.b, outerLine * edgeAlpha), wall, outerWall), glass, inside);
                }

                float near = Mathf.Clamp01(1f + d / thickness);
                near *= near;
                var body = Color.Lerp(glass, light, near * 0.6f);
                float see = Mathf.Lerp(clear, thick, near);
                return Over(Over(new Color(edge.r, edge.g, edge.b, outerLine * edgeAlpha), wall, outerWall), body, inside * see);
            };
        }

        public static Sprite GlassFront(LiquidShape shape, Palette palette, bool mixer = false, bool vial = false)
        {
            return Raster(HalfWidthOf(shape), GlassBottom, GlassTop(shape), GlassFrontShade(shape, palette, mixer, vial), PixelsPerUnit, default, FrontKey(shape, mixer, vial), palette);
        }

        private static Func<float, float, float, Color> GlassFrontShade(LiquidShape shape, Palette palette, bool mixer, bool vial)
        {
            Color highlight = palette.Highlight;
            Color rimLight = vial ? palette.VialRim : mixer ? palette.MixerRim : palette.Rim;
            Color rimDark = vial ? palette.VialRimShade : mixer ? palette.MixerRimShade : palette.RimShade;
            Color collarLight = vial ? palette.VialRim : palette.Wood;
            Color collarDark = vial ? palette.VialRimShade : palette.WoodShade;

            var ink = Color.Lerp(rimDark, palette.Outline, 0.55f);
            float a = shape.HalfWidth;
            float rimY = shape.Rim + 0.01f;
            float rimHalf = shape.NeckHalfWidth + Wall + (mixer ? RimOver + 0.06f : RimOver * 0.7f);
            float rimHigh = mixer ? RimHalfHeight * 1.25f : RimHalfHeight;
            float neck = shape.Rim - shape.Top;
            float collarY = shape.Top + neck * 0.42f;
            float collarHalf = shape.NeckHalfWidth + Wall + 0.035f;
            float bellyLow = Math.Max(0.2f, a * 0.55f);
            float bellyHigh = Math.Max(bellyLow + 0.2f, shape.Top - (shape.Top - a) * 0.35f);
            return (x, y, px) =>
            {
                float body = Inside(shape, x, y);
                var c = new Color(0f, 0f, 0f, 0f);

                float glint = Cover(-(body + Wall * 0.45f), px) * Cover(0.06f - Math.Abs(x + a * 0.6f + (y - bellyLow) * 0.04f), px);
                glint *= Mathf.Clamp01((y - bellyLow) / 0.25f) * Mathf.Clamp01((bellyHigh - y) / 0.25f);
                c = Over(c, highlight, glint * 0.92f);
                float dot = Cover(0.055f - Mathf.Sqrt((x + a * 0.36f) * (x + a * 0.36f) + (y - bellyHigh) * (y - bellyHigh)), px);
                c = Over(c, highlight, dot);

                if (!mixer)
                {
                    float band = Cover(-(body + Wall * 0.35f), px) * Cover(body + Wall * 1.2f, px);
                    float right = Mathf.Clamp01((x / Math.Max(0.1f, a) - 0.3f) / 0.45f);
                    float span = Mathf.Clamp01((y - bellyLow * 0.5f) / 0.2f) * Mathf.Clamp01((bellyHigh + 0.1f - y) / 0.2f);
                    c = Over(c, highlight, band * right * span * 0.65f);
                }
                if (neck > 0.05f)
                {
                    float neckGlint = Cover(0.018f - Math.Abs(x + shape.NeckHalfWidth * 0.45f), px) * Cover(y - shape.Top - 0.04f, px) * Cover(shape.Rim - 0.08f - y, px);
                    c = Over(c, highlight, neckGlint * 0.6f);

                    float collar = RoundBox(x, y - collarY, collarHalf, 0.045f, 0.035f);
                    c = Over(c, ink, Cover(Line * 0.8f - collar, px));
                    c = Over(c, y > collarY ? collarLight : collarDark, Cover(-collar, px));
                }

                if (mixer)
                {
                    for (float side = -1f; side <= 1f; side += 2f)
                    {
                        float hx = x - side * (a + Wall + 0.06f);
                        float hy = y - (shape.Top - 0.2f);
                        float ring = Math.Abs(Mathf.Sqrt(hx * hx + hy * hy) - 0.075f);
                        c = Over(c, ink, Cover(0.035f + Line * 0.6f - ring, px));
                        c = Over(c, rimDark, Cover(0.035f - ring, px));
                    }
                }

                float rim = RoundBox(x, y - rimY, rimHalf, rimHigh, 0.06f);
                c = Over(c, ink, Cover(Line - rim, px));
                Color rimColor = y < rimY - rimHigh * 0.2f || x > rimHalf * 0.55f ? rimDark : rimLight;
                c = Over(c, rimColor, Cover(-rim, px));
                float shine = Cover(-RoundBox(x + rimHalf * 0.4f, y - rimY - rimHigh * 0.25f, rimHalf * 0.3f, 0.022f, 0.022f), px);
                return Over(c, highlight, shine * 0.8f);
            };
        }

        public static Sprite WaxSeal(Palette palette)
        {
            var wax = Color.Lerp(palette.LiquidOf(0), palette.ShadeOf(0), 0.55f);
            var waxLight = Color.Lerp(palette.LiquidOf(0), Color.white, 0.15f);
            return Raster(0.5f, -0.42f, 0.3f, (x, y, px) =>
            {
                float blob = RoundBox(x, y - 0.06f, 0.44f, 0.17f, 0.15f);
                float drip1 = RoundBox(x + 0.2f, y + 0.12f, 0.06f, 0.16f, 0.06f);
                float drip2 = RoundBox(x - 0.13f, y + 0.07f, 0.05f, 0.11f, 0.05f);
                float d = Math.Min(blob, Math.Min(drip1, drip2));
                Color c = Over(new Color(0f, 0f, 0f, 0f), palette.Outline, Cover(Line - d, px));
                c = Over(c, wax, Cover(-d, px));
                float shine = Cover(-RoundBox(x + 0.16f, y - 0.13f, 0.14f, 0.03f, 0.03f), px);
                return Over(c, waxLight, shine * 0.8f);
            }, 160f);
        }

        public static Sprite Twinkle()
        {
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) =>
            {
                float ax = Math.Abs(x);
                float ay = Math.Abs(y);
                float star = Math.Min(ax / 0.5f + ay / 0.09f, ax / 0.09f + ay / 0.5f) - 1f;
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) / 0.22f);
                return new Color(1f, 1f, 1f, Mathf.Max(Cover(-star * 0.12f, px), core * core));
            }, 96f);
        }

        public static Sprite MixerBadge(Palette palette)
        {
            Vector2[] centers = new[] { new Vector2(-0.15f, 0.1f), new Vector2(0.15f, 0.1f), new Vector2(0f, -0.15f) };
            Color[] colors = new[] { palette.LiquidOf(0), palette.LiquidOf(2), palette.LiquidOf(1) };
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) =>
            {
                var c = new Color(0f, 0f, 0f, 0f);
                for (int i = 0; i < 3; i++)
                {
                    float dx = x - centers[i].x;
                    float dy = y - centers[i].y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - 0.2f;
                    c = Over(c, palette.Outline, Cover(Line * 0.9f - d, px));
                    c = Over(c, colors[i], Cover(-d, px));
                }

                return c;
            }, 160f);
        }

        public static Sprite Cork(Palette palette)
        {
            const float top = 0.25f;
            const float bottom = -0.25f;
            float[] dotsAt = new[] { -0.2f, -0.08f, 0.05f, 0.04f, -0.05f, -0.16f, 0.22f, -0.12f, 0.14f, 0.14f, -0.26f, 0.1f };
            return Raster(0.5f, bottom - 0.02f, top + 0.02f, (x, y, px) =>
            {
                float t = (y - bottom) / (top - bottom);
                float half = Mathf.Lerp(0.36f, 0.44f, t);
                float d = Math.Max(Math.Abs(x) - half, Math.Max(y - top, bottom - y)) + 0.0f;
                float rounded = RoundBox(x, y, half, (top - bottom) / 2f, 0.07f);
                d = Math.Max(d, rounded);
                float line = Cover(-d, px);
                float fill = Cover(-(d + Line * 0.8f), px);
                Color body = x > half * 0.45f ? palette.CorkShade : palette.Cork;
                Color c = Over(new Color(palette.Outline.r, palette.Outline.g, palette.Outline.b, line), body, fill);
                float dots = 0f;
                for (int i = 0; i < dotsAt.Length; i += 2)
                {
                    float dx = x - dotsAt[i];
                    float dy = y - dotsAt[i + 1];
                    dots = Math.Max(dots, Cover(0.028f - Mathf.Sqrt(dx * dx + dy * dy), px));
                }

                c = Over(c, palette.CorkDot, dots * fill);
                float shine = Cover(-RoundBox(x + 0.18f, y - 0.13f, 0.11f, 0.03f, 0.03f), px);
                return Over(c, palette.Highlight, shine * 0.8f);
            });
        }

        public static Sprite WaxCap()
        {
            return Raster(WaxHalf, WaxBottom, WaxTop, (x, y, px) =>
            {
                float d = WaxDistance(x, y);
                float alpha = Cover(-d, px);
                if (alpha <= 0f)
                {
                    return new Color(0f, 0f, 0f, 0f);
                }

                Vector3 n = WaxNormal(x, y);
                float lit = Mathf.Max(0f, n.x * -0.5f + n.y * 0.45f + n.z * 0.74f);
                float lum = 0.3f + 0.66f * lit;
                lum *= 0.78f + 0.22f * Mathf.Clamp01(-d / 0.05f);
                float r = Mathf.Sqrt(x * x + (y - WaxStampY) * (y - WaxStampY));
                if (r < WaxStampR)
                {
                    lum *= 0.88f + 0.1f * Mathf.Clamp01((y - WaxStampY + WaxStampR) / (2f * WaxStampR));
                }
                else if (r < WaxStampR + 0.04f)
                {
                    float t = (r - WaxStampR) / 0.04f;
                    lum *= y > WaxStampY ? 0.7f + 0.3f * t : 1.12f - 0.12f * t;
                }

                return new Color(lum, lum, lum, alpha);
            });
        }

        public static Sprite WaxShine()
        {
            return Raster(WaxHalf, WaxBottom, WaxTop, (x, y, px) =>
            {
                if (WaxDistance(x, y) > -0.015f)
                {
                    return new Color(1f, 1f, 1f, 0f);
                }

                float streak = Soft(((x + 0.33f) / 0.05f) * ((x + 0.33f) / 0.05f) + ((y + 0.08f) / 0.34f) * ((y + 0.08f) / 0.34f));
                float top = Soft(((x + 0.12f) / 0.26f) * ((x + 0.12f) / 0.26f) + ((y - 0.37f) / 0.04f) * ((y - 0.37f) / 0.04f));
                float tips = 0f;
                foreach (Vector4 drip in WaxDrips)
                {
                    float bx = x - (drip.x - drip.w * 0.35f);
                    float by = y - (WaxSleeveBottom - drip.y + drip.w * 0.6f);
                    tips = Mathf.Max(tips, Soft((bx * bx + by * by) / (0.028f * 0.028f)));
                }

                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.7f * streak + 0.65f * top + 0.7f * tips));
            });
        }

        private const float WaxHalf = 0.66f;
        private const float WaxBottom = -1.05f;
        private const float WaxTop = 0.5f;
        private const float WaxSleeveHalf = 0.56f;
        private const float WaxSleeveBottom = -0.5f;
        private const float WaxCapTop = 0.42f;
        private const float WaxStampY = -0.16f;
        private const float WaxStampR = 0.27f;

        private static readonly Vector4[] WaxDrips =
        {
            new Vector4(-0.38f, 0.22f, 0.12f, 0.085f),
            new Vector4(-0.06f, 0.46f, 0.14f, 0.095f),
            new Vector4(0.24f, 0.16f, 0.11f, 0.08f),
            new Vector4(0.44f, 0.34f, 0.1f, 0.075f),
        };

        private static float WaxDistance(float x, float y)
        {
            float middle = (WaxCapTop - 0.08f + WaxSleeveBottom) * 0.5f;
            float half = (WaxCapTop - 0.08f - WaxSleeveBottom) * 0.5f;
            float d = RoundBox(x, y - middle, WaxSleeveHalf, half, 0.2f);
            d = SmoothUnion(d, Ellipse(x, y - (WaxCapTop - 0.14f), 0.5f, 0.14f), 0.1f);
            d = SmoothUnion(d, Ellipse(x, y - (WaxSleeveBottom + 0.06f), 0.6f, 0.1f), 0.08f);
            foreach (Vector4 drip in WaxDrips)
            {
                d = SmoothUnion(d, Drip(x - drip.x, y - WaxSleeveBottom, drip.z, drip.w, drip.y), 0.07f);
            }

            return d;
        }

        private static float Drip(float x, float y, float r1, float r2, float length)
        {
            if (y > 0f)
            {
                return Mathf.Sqrt(x * x + y * y) - r1;
            }

            if (y < -length)
            {
                return Mathf.Sqrt(x * x + (y + length) * (y + length)) - r2;
            }

            return Mathf.Abs(x) - Mathf.Lerp(r1, r2, -y / Mathf.Max(0.001f, length));
        }

        private static Vector3 WaxNormal(float x, float y)
        {
            if (y < WaxSleeveBottom + 0.02f)
            {
                foreach (Vector4 drip in WaxDrips)
                {
                    float t = Mathf.Clamp01((WaxSleeveBottom - y) / Mathf.Max(0.001f, drip.y));
                    float r = Mathf.Lerp(drip.z, drip.w, t);
                    float dx = (x - drip.x) / (r + 0.04f);
                    if (Mathf.Abs(dx) < 1f)
                    {
                        float tipY = WaxSleeveBottom - drip.y;
                        float ny = y < tipY ? Mathf.Clamp((y - tipY) / drip.w, -0.95f, 0f) : -0.15f;
                        return new Vector3(dx, ny, Mathf.Sqrt(Mathf.Max(0.05f, 1f - dx * dx - ny * ny))).normalized;
                    }
                }
            }

            float nx = Mathf.Clamp(x / (WaxSleeveHalf + 0.02f), -0.98f, 0.98f);
            float nyTop = y > WaxCapTop - 0.14f ? Mathf.Clamp01((y - (WaxCapTop - 0.14f)) / 0.14f) : 0f;
            return new Vector3(nx * (1f - nyTop * 0.5f), nyTop, Mathf.Sqrt(Mathf.Max(0.05f, 1f - nx * nx * (1f - nyTop) - nyTop * nyTop))).normalized;
        }

        private static float Ellipse(float x, float y, float rx, float ry)
        {
            float k = Mathf.Sqrt((x / rx) * (x / rx) + (y / ry) * (y / ry));
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        private static float SmoothUnion(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        private static float Soft(float squared)
        {
            return Mathf.Exp(-2.5f * squared);
        }

        public static Sprite Symbol(int index, Color edge)
        {
            const float half = 0.5f;
            return Raster(half, -half, half, (x, y, px) =>
            {
                float d = SymbolDistance(index % Palette.Liquids, x, y);
                float fill = Cover(-d, px);
                float rim = Cover(0.07f - d, px);
                return Over(new Color(edge.r, edge.g, edge.b, rim * 0.55f), Color.white, fill);
            }, 128f);
        }

        public static Sprite Disc(float softness)
        {
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) =>
            {
                float d = Mathf.Sqrt(x * x + y * y) - 0.5f;
                float a = softness > 0f ? Mathf.Clamp01(-d / softness) : Cover(-d, px);
                return new Color(1f, 1f, 1f, a);
            }, 64f);
        }

        public static Sprite Mist()
        {
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) =>
            {
                float v = Lump(x + 0.17f, y + 0.02f, 0.3f) + Lump(x - 0.15f, y + 0.05f, 0.28f) + Lump(x, y - 0.07f, 0.32f) + 0.6f * Lump(x - 0.3f, y - 0.05f, 0.18f);
                float edge = Mathf.Clamp01((0.5f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y))) / 0.12f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(v * 0.75f) * edge);
            }, 64f);
        }

        private static float Lump(float x, float y, float radius)
        {
            return Mathf.Exp(-2f * (x * x + y * y) / (radius * radius));
        }

        public static Sprite Bar()
        {
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) => new Color(1f, 1f, 1f, Cover(-RoundBox(x, y, 0.5f, 0.5f, 0.2f), px)), 64f);
        }

        public static Sprite Pointer(Palette palette)
        {
            return Pointer(palette.Outline, palette.Highlight);
        }

        public static Sprite Pointer(Color outline, Color fill)
        {
            return Raster(0.5f, -0.5f, 0.5f, (x, y, px) =>
            {
                float d = Triangle(x, -y * 1.05f + 0.05f, 0.42f) - 0.06f;
                Color c = Over(new Color(outline.r, outline.g, outline.b, Cover(0.08f - d, px)), fill, Cover(-d, px));
                return c;
            }, 160f);
        }

        public static Sprite Plate(Color fill, Color rim, float radius, float rimWidth, float texelsPerUnit)
        {
            float half = radius + 1f;
            float border = (radius + 0.5f) * texelsPerUnit;
            return Raster(half, -half, half, (x, y, px) =>
            {
                float box = RoundBox(x, y, half - px, half - px, radius);
                float outer = Cover(-box, px);
                float inner = Cover(-(box + rimWidth), px);
                var c = Color.Lerp(rim, fill, inner);
                return new Color(c.r, c.g, c.b, c.a * outer);
            }, texelsPerUnit, new Vector4(border, border, border, border));
        }

        public static Sprite Backdrop(Palette palette)
        {
            const int w = 96;
            const int h = 384;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[w * h];
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    float t = j / (h - 1f);
                    var c = Color.Lerp(palette.FieldDeep, palette.Field, t);
                    float dx = (i - w / 2f) / (w / 2f);
                    float dy = (j - h * 0.55f) / (h * 0.45f);
                    float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx * 0.8f + dy * dy));
                    c = Color.Lerp(c, palette.Glow, glow * glow * palette.Glow.a);
                    float wash = 0.55f * Noise(i / 22f, j / 22f) + 0.3f * Noise(i / 9f + 17f, j / 9f) + 0.15f * Noise(i / 4f + 41f, j / 4f + 7f);
                    float shade = 1f + (wash - 0.5f) * 0.16f - dx * dx * 0.12f;
                    pixels[j * w + i] = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        }

        public static Sprite Plank(Palette palette)
        {
            const float halfWidth = 0.4f;
            const float height = 0.24f;
            const float ppu = 160f;
            float ends = 0.12f * ppu;
            return Raster(halfWidth, -height, 0f, (x, y, px) =>
            {
                float box = RoundBox(x, y + height / 2f, halfWidth - 0.01f, height / 2f - 0.01f, 0.05f);
                float line = Cover(-box, px);
                float fill = Cover(-(box + Line * 0.8f), px);
                float t = (y + height) / height;
                Color body = t > 0.7f ? palette.WoodLight : t < 0.3f ? palette.WoodShade : palette.Wood;
                float grain = Cover(0.005f - Math.Abs(y + height * 0.45f), px) * 0.45f + Cover(0.004f - Math.Abs(y + height * 0.58f), px) * 0.3f;
                Color c = Over(new Color(palette.Outline.r, palette.Outline.g, palette.Outline.b, line), body, fill);
                return Over(c, palette.WoodShade, grain * fill);
            }, ppu, new Vector4(ends, 0f, ends, 0f));
        }

        private static float Inside(LiquidShape shape, float x, float y)
        {
            float d = float.MaxValue;
            foreach (List<P2> part in shape.Parts)
            {
                d = Math.Min(d, PolygonDistance(part, x, y));
            }

            return d;
        }

        private static float PolygonDistance(List<P2> polygon, float x, float y)
        {
            float nearest = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                P2 a = polygon[j];
                P2 b = polygon[i];
                float ex = b.X - a.X;
                float ey = b.Y - a.Y;
                float wx = x - a.X;
                float wy = y - a.Y;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey + 1e-9f));
                float dx = wx - ex * t;
                float dy = wy - ey * t;
                nearest = Math.Min(nearest, dx * dx + dy * dy);
                if ((a.Y > y) != (b.Y > y) && x < a.X + (y - a.Y) * ex / ey)
                {
                    inside = !inside;
                }
            }

            float d = Mathf.Sqrt(nearest);
            return inside ? -d : d;
        }

        private static float RoundBox(float x, float y, float hx, float hy, float radius)
        {
            float qx = Math.Abs(x) - hx + radius;
            float qy = Math.Abs(y) - hy + radius;
            float outside = Mathf.Sqrt(Math.Max(qx, 0f) * Math.Max(qx, 0f) + Math.Max(qy, 0f) * Math.Max(qy, 0f));
            return outside + Math.Min(Math.Max(qx, qy), 0f) - radius;
        }

        private static float Triangle(float x, float y, float r)
        {
            const float k = 1.7320508f;
            x = Math.Abs(x) - r * k / 2f;
            y = y + r / 2f;
            if (x + k * y > 0f)
            {
                float nx = (x - k * y) / 2f;
                float ny = (-k * x - y) / 2f;
                x = nx;
                y = ny;
            }

            x -= Mathf.Clamp(x, -r * k, 0f);
            return -Mathf.Sqrt(x * x + y * y) * Math.Sign(y);
        }

        private static float SymbolDistance(int index, float x, float y)
        {
            switch (index)
            {
                case 0:
                    return Mathf.Sqrt(x * x + y * y) - 0.34f;
                case 1:
                    return RoundBox(x, y, 0.3f, 0.3f, 0.06f);
                case 2:
                    return Triangle(x, y + 0.05f, 0.4f) - 0.04f;
                case 3:
                    return Math.Min(RoundBox(x, y, 0.36f, 0.11f, 0.05f), RoundBox(x, y, 0.11f, 0.36f, 0.05f));
                case 4:
                    return Moon(x, y);
                case 5:
                    return RoundBox((x + y) * 0.7071f, (x - y) * 0.7071f, 0.26f, 0.26f, 0.05f);
                case 6:
                    return Drop(x, y);
                case 7:
                    return Heart(x, y + 0.02f);
                case 8:
                    return Hexagon(x, y, 0.33f);
                default:
                    return Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.27f) - 0.08f;
            }
        }

        private static float Drop(float x, float y)
        {
            float circle = Mathf.Sqrt(x * x + (y + 0.1f) * (y + 0.1f)) - 0.25f;
            float tip = Triangle(x, (y - 0.12f) * 1.1f, 0.3f);
            return Math.Min(circle, tip) - 0.01f;
        }

        private static float Heart(float x, float y)
        {
            float left = Mathf.Sqrt((x + 0.14f) * (x + 0.14f) + (y - 0.08f) * (y - 0.08f)) - 0.17f;
            float right = Mathf.Sqrt((x - 0.14f) * (x - 0.14f) + (y - 0.08f) * (y - 0.08f)) - 0.17f;
            float point = Triangle(x, -(y + 0.02f) * 1.15f, 0.36f) - 0.02f;
            return Math.Min(Math.Min(left, right), point);
        }

        private static float Hexagon(float x, float y, float r)
        {
            x = Math.Abs(x);
            y = Math.Abs(y);
            return Math.Max(x * 0.8660254f + y * 0.5f, y) - r;
        }

        private static float Moon(float x, float y)
        {
            float outer = Mathf.Sqrt(x * x + y * y) - 0.34f;
            float cut = Mathf.Sqrt((x - 0.16f) * (x - 0.16f) + (y - 0.1f) * (y - 0.1f)) - 0.27f;
            return Math.Max(outer, -cut);
        }

        private static float Noise(float x, float y)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float bottom = Mathf.Lerp(Hash(x0, y0), Hash(x0 + 1, y0), fx);
            float top = Mathf.Lerp(Hash(x0, y0 + 1), Hash(x0 + 1, y0 + 1), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / 4294967295f;
            }
        }

        private static float Cover(float inside, float pixel)
        {
            return Mathf.Clamp01(inside / pixel + 0.5f);
        }

        private static Color Over(Color below, Color above, float amount)
        {
            float a = Mathf.Clamp01(amount) * above.a;
            float outA = a + below.a * (1f - a);
            if (outA <= 0f)
            {
                return new Color(0f, 0f, 0f, 0f);
            }

            float r = (above.r * a + below.r * below.a * (1f - a)) / outA;
            float g = (above.g * a + below.g * below.a * (1f - a)) / outA;
            float b = (above.b * a + below.b * below.a * (1f - a)) / outA;
            return new Color(r, g, b, outA);
        }

        private static Sprite Raster(float halfWidth, float bottom, float top, Func<float, float, float, Color> shade, float pixelsPerUnit = PixelsPerUnit, Vector4 border = default, string key = null, Palette palette = null)
        {
            int w = Mathf.CeilToInt(halfWidth * 2f * pixelsPerUnit);
            int h = Mathf.CeilToInt((top - bottom) * pixelsPerUnit);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            Color[] pixels = TakeAhead(key, palette, w * h) ?? Pixels(w, h, halfWidth, bottom, pixelsPerUnit, shade);

            texture.SetPixels(pixels);
            texture.Apply(true, true);
            var pivot = new Vector2(0.5f, -bottom / (top - bottom));
            return Sprite.Create(texture, new Rect(0, 0, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        }

        private static Color[] Pixels(int w, int h, float halfWidth, float bottom, float pixelsPerUnit, Func<float, float, float, Color> shade)
        {
            var pixels = new Color[w * h];
            float px = 1f / pixelsPerUnit;
            for (int j = 0; j < h; j++)
            {
                float y = bottom + (j + 0.5f) * px;
                for (int i = 0; i < w; i++)
                {
                    float x = -halfWidth + (i + 0.5f) * px;
                    pixels[j * w + i] = shade(x, y, px * 1.2f);
                }
            }

            return pixels;
        }

        private static float GlassBottom => -(Wall + Line) - 0.03f;

        private static float GlassTop(LiquidShape shape)
        {
            return shape.Rim + RimHalfHeight * 1.3f + Line + 0.05f;
        }

        private static string BackKey(LiquidShape shape, bool mixer)
        {
            return "back/" + shape.Vessel + "/" + shape.Capacity + "/" + mixer;
        }

        private static string FrontKey(LiquidShape shape, bool mixer, bool vial)
        {
            return "front/" + shape.Vessel + "/" + shape.Capacity + "/" + mixer + "/" + vial;
        }

        private static void Start(string key, Palette palette, Func<float, float, float, Color> shade, float halfWidth, float bottom, float top)
        {
            if (palette.GlassAhead.ContainsKey(key) || Application.platform == RuntimePlatform.WebGLPlayer)
            {
                return;
            }

            int w = Mathf.CeilToInt(halfWidth * 2f * PixelsPerUnit);
            int h = Mathf.CeilToInt((top - bottom) * PixelsPerUnit);
            palette.GlassAhead[key] = System.Threading.Tasks.Task.Run(() => Pixels(w, h, halfWidth, bottom, PixelsPerUnit, shade));
        }

        private static Color[] TakeAhead(string key, Palette palette, int count)
        {
            if (key == null || palette == null || !palette.GlassAhead.TryGetValue(key, out Task<Color[]> ahead))
            {
                return null;
            }

            palette.GlassAhead.Remove(key);
            try
            {
                Color[] pixels = ahead.Result;
                return pixels.Length == count ? pixels : null;
            }
            catch (AggregateException e)
            {
                Debug.LogWarning("Shapes: the glass drawn ahead failed, it is drawn now: " + e.InnerException?.Message);
                return null;
            }
        }
    }
}
