namespace LiquidSort.Core
{
    public enum OrdersEntry
    {
        FirstOrder,
        ContinueOrder,
        NextOrder,
    }

    public static class OrdersMenu
    {
        public static OrdersEntry EntryOf(GameModel model)
        {
            if (model.HasAttempt(GameMode.Orders))
            {
                return OrdersEntry.ContinueOrder;
            }

            return model.OrdersNumber == 1 ? OrdersEntry.FirstOrder : OrdersEntry.NextOrder;
        }

        public static LevelInfo OrderOf(GameModel model)
        {
            return model.At(GameMode.Orders, model.OrdersNumber);
        }
    }
}
