using System.Collections.Generic;

namespace LiquidSort.Core
{
    public sealed class OrderTrail
    {
        public const int Stretch = OrderBook.Handmade;

        private readonly TrailNode[] _nodes = new TrailNode[Stretch];

        public OrderTrail()
        {
            for (int i = 0; i < Stretch; i++)
            {
                _nodes[i] = new TrailNode(i);
                OrderCard card = OrderBook.At(i);
                _nodes[i].OrderId = card.OrderId;
                _nodes[i].Revision = card.Revision;
            }
        }

        public IReadOnlyList<TrailNode> Nodes => _nodes;

        public int DoneCount { get; private set; }

        public int Current { get; private set; }

        public void Fill(PotionOrder order, OrderHistory history)
        {
            int now = order.Begun ? order.Card.Number : 0;
            bool nowDone = order.Begun && order.Phase == OrderPhase.Result && order.Sealed;
            DoneCount = 0;
            Current = -1;
            foreach (TrailNode node in _nodes)
            {
                node.Clear();
                int i = node.Number;
                if (i < now || (i == now && nowDone))
                {
                    OrderRecord record = history.Find(node.OrderId, node.Revision);
                    if (record != null && record.Rated)
                    {
                        Done(node, record.Stars, record.Total);
                    }
                    else if (i == now && order.Rated)
                    {
                        Done(node, order.Stars, order.TotalStars);
                    }
                    else
                    {
                        node.State = TrailState.Unscored;
                    }

                    DoneCount++;
                }
                else if (i == now || (i == now + 1 && nowDone))
                {
                    bool underway = i == now && order.Begun && order.Phase != OrderPhase.None && order.Phase != OrderPhase.Request;
                    node.State = underway ? TrailState.Underway : TrailState.Now;
                    node.Brew = underway ? System.Math.Min(order.BatchIndex + 1, PotionOrder.BatchCount) : 0;
                    Current = i;
                }
                else if (i == now + 1 || (i == now + 2 && nowDone))
                {
                    node.State = TrailState.Next;
                }
                else
                {
                    node.State = TrailState.Locked;
                }
            }
        }

        private static void Done(TrailNode node, IReadOnlyList<int> stars, int total)
        {
            node.State = TrailState.Done;
            node.Stars = stars;
            node.Total = total;
        }
    }
}
