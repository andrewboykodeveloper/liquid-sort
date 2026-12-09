namespace LiquidSort.Core
{
    public readonly struct PurchaseResult
    {
        public PurchaseResult(StoreSource source, string sku, PurchaseStatus status, string order = null,
            Verification verification = Verification.Unknown, string context = null)
        {
            Source = source;
            Sku = sku;
            Status = status;
            Order = order;
            Verification = verification;
            Context = context;
        }

        public StoreSource Source { get; }

        public string Sku { get; }

        public PurchaseStatus Status { get; }

        public string Order { get; }

        public Verification Verification { get; }

        public string Context { get; }
    }
}
