using UnityEngine;

namespace LiquidSort.Unity
{
    public static class PotionArt
    {
        public const string Panel = ArtKeys.TpPanel;
        public const string Primary = ArtKeys.SkinGold;
        public const string Secondary = ArtKeys.SkinWood;
        public const string Hand = ArtKeys.TpHand;

        public static Vector2 HandPivot => new Vector2(0.4049f, 0f);
    }
}
