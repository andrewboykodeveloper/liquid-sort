namespace LiquidSort.Core
{
    public readonly struct PurchaseStep
    {
        internal PurchaseStep(PurchaseOutcome outcome, string confirm = null)
        {
            Outcome = outcome;
            Confirm = confirm;
        }

        public PurchaseOutcome Outcome { get; }

        public string Confirm { get; }

        public override string ToString()
        {
            return Confirm == null ? "purchase: " + Outcome : "purchase: " + Outcome + ", confirm asked";
        }
    }
}
