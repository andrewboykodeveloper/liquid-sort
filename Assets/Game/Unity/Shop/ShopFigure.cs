using UnityEngine;

namespace LiquidSort.Unity
{
    internal readonly struct ShopFigure
    {
        public ShopFigure(string art, float width, float height, float anchorX, float anchorY, float headX = 0f, float headY = 0f)
        {
            Art = art;
            Size = new Vector2(width, height);
            Anchor = new Vector2(anchorX, anchorY);
            Head = new Vector2(headX, headY);
        }

        public string Art { get; }

        public Vector2 Size { get; }

        public Vector2 Anchor { get; }

        public Vector2 Head { get; }
    }
}
