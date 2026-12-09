namespace LiquidSort.Unity
{
    internal sealed class ShopCast
    {
        public ShopLayer Hero { get; set; }

        public ShopLayer Cat { get; set; }

        public ShopLayer Guest { get; set; }

        public void Clear()
        {
            Hero = null;
            Cat = null;
            Guest = null;
        }
    }
}
