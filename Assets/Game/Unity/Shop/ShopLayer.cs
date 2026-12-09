using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    internal sealed class ShopLayer
    {
        public ShopLayer(VisualElement element)
        {
            Element = element;
        }

        public VisualElement Element { get; }

        public ShopFigure Figure { get; private set; }

        public float Scale { get; private set; }

        public bool Flip { get; private set; }

        public float Parallax { get; private set; }

        public bool Soft { get; private set; }

        public ShopKeys X { get; } = new ShopKeys();

        public ShopKeys Y { get; } = new ShopKeys();

        public ShopKeys Alpha { get; } = new ShopKeys();

        internal void Set(ShopFigure figure, float x, float y, float scale, bool flip, float parallax, bool soft, float alpha)
        {
            Figure = figure;
            Scale = scale;
            Flip = flip;
            Parallax = parallax;
            Soft = soft;
            X.Hold(x);
            Y.Hold(y);
            Alpha.Hold(alpha);
        }
    }
}
