using System;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    internal sealed class ShopStage
    {
        public const float WorldWidth = 752f;
        public const float WorldHeight = 1392f;

        private const float RestX = 376f;
        private const float RestY = 696f;

        private const string LayerClass = "shop-layer";
        private const string ShadowClass = "shop-shadow";
        private const string GlowClass = "shop-glow";
        private const string SparkClass = "shop-spark";

        private readonly VisualElement _stage;
        private readonly ShopLayer[] _layers;
        private readonly Func<string, Sprite> _art;
        private readonly Sprite _soft;
        private int _used;
        private float _viewX;
        private float _viewY;
        private float _perPixel = 1f;

        public ShopStage(VisualElement stage, VisualElement[] slots, Func<string, Sprite> art, Sprite soft)
        {
            _stage = stage;
            _art = art;
            _soft = soft;
            _layers = new ShopLayer[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                _layers[i] = new ShopLayer(slots[i]);
            }
        }

        public static VisualElement[] Slots(VisualElement stage)
        {
            var slots = new System.Collections.Generic.List<VisualElement>();
            for (int i = 0; i < stage.childCount; i++)
            {
                if (stage[i].ClassListContains(LayerClass))
                {
                    slots.Add(stage[i]);
                }
            }

            return slots.ToArray();
        }

        internal enum Tint
        {
            Shadow,
            Glow,
            Spark,
        }

        public ShopKeys CameraX { get; } = new ShopKeys();

        public ShopKeys CameraWidth { get; } = new ShopKeys();

        public ShopKeys CameraY { get; } = new ShopKeys();

        public float PerPixel => _perPixel;

        public void Clear()
        {
            foreach (ShopLayer layer in _layers)
            {
                layer.Element.AddToClassList(ScreenHost.HiddenClass);
            }

            _used = 0;
        }

        public void Camera(float x, float width, float middle)
        {
            CameraX.Hold(x);
            CameraWidth.Hold(width);
            CameraY.Hold(middle);
        }

        public void CameraKey(float time, float x, float width, float middle)
        {
            CameraX.Key(time, x);
            CameraWidth.Key(time, width);
            CameraY.Key(time, middle);
        }

        public ShopLayer Add(ShopFigure figure, float x, float y, float scale, bool flip = false, float parallax = 1f)
        {
            ShopLayer layer = Next();
            layer.Set(figure, x, y, scale, flip, parallax, false, 1f);
            VisualElement element = layer.Element;
            element.style.backgroundImage = new StyleBackground(_art(figure.Art));
            element.style.scale = new Scale(new Vector3(flip ? -1f : 1f, 1f, 1f));
            Paint(element, null);
            return layer;
        }

        public ShopLayer AddSoft(Tint tint, float x, float y, float width, float height, float alpha)
        {
            ShopLayer layer = Next();
            layer.Set(new ShopFigure(null, width, height, 0f, 0f), x, y, 1f, false, 1f, true, alpha);
            VisualElement element = layer.Element;
            element.style.backgroundImage = new StyleBackground(_soft);
            element.style.scale = new Scale(Vector3.one);
            Paint(element, tint == Tint.Shadow ? ShadowClass : tint == Tint.Glow ? GlowClass : SparkClass);
            return layer;
        }

        public bool Place(float time)
        {
            Rect bounds = _stage.layout;
            float width = bounds.width;
            float height = bounds.height;
            if (float.IsNaN(width) || width < 1f || height < 1f)
            {
                return false;
            }

            float shownWidth = CameraWidth.At(time);
            float middleX = CameraX.At(time) + shownWidth / 2f;
            float middleY = CameraY.At(time);
            float shownHeight = shownWidth * height / width;
            if (shownHeight > WorldHeight)
            {
                shownHeight = WorldHeight;
                shownWidth = shownHeight * width / height;
            }

            _viewX = Within(middleX - shownWidth / 2f, shownWidth, WorldWidth);
            _viewY = Within(middleY - shownHeight / 2f, shownHeight, WorldHeight);
            _perPixel = width / shownWidth;
            float restX = _viewX + shownWidth / 2f;
            float restY = _viewY + shownHeight / 2f;
            for (int i = 0; i < _used; i++)
            {
                Put(_layers[i], time, restX, restY);
            }

            return true;
        }

        public Vector2 ToStage(Vector2 world)
        {
            return new Vector2((world.x - _viewX) * _perPixel, (world.y - _viewY) * _perPixel);
        }

        public Vector2 HeadOf(ShopLayer layer, float time)
        {
            ShopFigure figure = layer.Figure;
            float s = layer.Scale;
            float anchor = layer.Flip ? figure.Size.x - figure.Anchor.x : figure.Anchor.x;
            float head = layer.Flip ? figure.Size.x - figure.Head.x : figure.Head.x;
            return new Vector2(layer.X.At(time) + (head - anchor) * s, layer.Y.At(time) + (figure.Head.y - figure.Anchor.y) * s);
        }

        private static float Within(float start, float shown, float whole)
        {
            return shown >= whole ? (whole - shown) / 2f : Mathf.Clamp(start, 0f, whole - shown);
        }

        private ShopLayer Next()
        {
            ShopLayer layer = _layers[Math.Min(_used, _layers.Length - 1)];
            _used = Math.Min(_used + 1, _layers.Length);
            layer.Element.RemoveFromClassList(ScreenHost.HiddenClass);
            return layer;
        }

        private static void Paint(VisualElement element, string tint)
        {
            element.EnableInClassList(ShadowClass, tint == ShadowClass);
            element.EnableInClassList(GlowClass, tint == GlowClass);
            element.EnableInClassList(SparkClass, tint == SparkClass);
        }

        private void Put(ShopLayer layer, float time, float restX, float restY)
        {
            ShopFigure figure = layer.Figure;
            float s = layer.Scale;
            float width = figure.Size.x * s;
            float height = figure.Size.y * s;
            float x = layer.X.At(time);
            float y = layer.Y.At(time);
            float left;
            float top;
            if (layer.Soft)
            {
                left = x - width / 2f;
                top = y - height / 2f;
            }
            else
            {
                float anchor = layer.Flip ? figure.Size.x - figure.Anchor.x : figure.Anchor.x;
                left = x - anchor * s;
                top = y - figure.Anchor.y * s;
            }

            if (layer.Parallax < 1f)
            {
                left += (restX - RestX) * (1f - layer.Parallax);
                top += (restY - RestY) * (1f - layer.Parallax);
            }

            IStyle style = layer.Element.style;
            style.left = (left - _viewX) * _perPixel;
            style.top = (top - _viewY) * _perPixel;
            style.width = width * _perPixel;
            style.height = height * _perPixel;
            style.opacity = layer.Alpha.At(time);
        }
    }
}
