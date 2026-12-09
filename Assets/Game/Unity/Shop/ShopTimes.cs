namespace LiquidSort.Unity
{
    public sealed class ShopTimes
    {
        public ShopTimes(float door, float counter, float handover)
        {
            Door = door;
            Counter = counter;
            Handover = handover;
        }

        public float Door { get; }

        public float Counter { get; }

        public float Handover { get; }
    }
}
