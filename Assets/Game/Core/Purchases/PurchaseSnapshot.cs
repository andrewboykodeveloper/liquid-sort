namespace LiquidSort.Core
{
    public readonly struct PurchaseSnapshot
    {
        public PurchaseSnapshot(StoreSource source, string sku, Ownership ownership, bool complete, string context)
        {
            Source = source;
            Sku = sku;
            Ownership = ownership;
            Complete = complete;
            Context = context;
        }

        public StoreSource Source { get; }

        public string Sku { get; }

        public Ownership Ownership { get; }

        public bool Complete { get; }

        public string Context { get; }
    }
}
