namespace LiquidSort.Core
{
    public readonly struct CatalogEntry
    {
        public CatalogEntry(StoreSource source, string sku, CatalogStatus status, string price)
        {
            Source = source;
            Sku = sku;
            Status = status;
            Price = price;
        }

        public StoreSource Source { get; }

        public string Sku { get; }

        public CatalogStatus Status { get; }

        public string Price { get; }
    }
}
