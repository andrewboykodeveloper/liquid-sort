using System;

namespace LiquidSort.Core
{
    public sealed class ShopFlow
    {
        private readonly PotionCourse _course;
        private readonly OrderHistory _history;
        private readonly VisitLog _visits;
        private readonly IShopActions _actions;
        private readonly float _doorSeconds;
        private readonly float _counterSeconds;
        private readonly float _handoverSeconds;
        private readonly string _tobias;
        private readonly string _greta;

        private int _seenCard = -2;
        private string _seenOrder;
        private OrderScreen _seenScreen;
        private bool _entered;
        private bool _visitNow;
        private OrderCard _keptCard;
        private int _keptTotal = -1;

        public ShopFlow(PotionCourse course, OrderHistory history, VisitLog visits, IShopActions actions, float doorSeconds, float counterSeconds,
            float handoverSeconds)
        {
            _course = course;
            _history = history;
            _visits = visits;
            _actions = actions;
            _doorSeconds = doorSeconds;
            _counterSeconds = counterSeconds;
            _handoverSeconds = handoverSeconds;
            _tobias = OrderBook.At(0).OrderId;
            _greta = OrderBook.At(1).OrderId;
        }

        public event Action<ShopScene> SceneChanged;

        public ShopScene Scene { get; private set; }

        public float Time { get; private set; }

        public bool MapOpen { get; private set; }

        public int RecordNode { get; private set; } = -1;

        public int NoteNode { get; private set; } = -1;

        public OrderTrail Trail { get; } = new OrderTrail();

        public bool HistoryFailed => _history.SaveFailed;

        public bool Staged => Is(_course.Order.Card.OrderId);

        public bool Is(string orderId)
        {
            return orderId == _tobias || orderId == _greta;
        }

        public void Entered()
        {
            _entered = true;
            _seenCard = -2;
            _seenOrder = null;
        }

        public void Tick(float dt)
        {
            Sync();
            Time += dt;
            if (Scene == ShopScene.Door && Time >= _doorSeconds)
            {
                if (_course.Order.Card.OrderId == _greta)
                {
                    ReachRequest();
                }
                else
                {
                    Go(ShopScene.Counter);
                }
            }
            else if (Scene == ShopScene.Counter && Time >= _counterSeconds)
            {
                ReachRequest();
            }
            else if (Scene == ShopScene.Handover && Time >= _handoverSeconds)
            {
                EndHandover();
            }

            KeepHistory();
        }

        public bool TryStoryNext()
        {
            if (Scene != ShopScene.ArrivalLetter)
            {
                return false;
            }

            _actions.StoryNext();
            return true;
        }

        public bool TryEnterShop()
        {
            if (Scene != ShopScene.ArrivalDoor)
            {
                return false;
            }

            int card = _course.First.Card;
            _actions.StoryNext();
            if (card < FirstPotion.Cards - 1 && _course.First.Card == card + 1)
            {
                _actions.StoryNext();
            }

            return true;
        }

        public bool TryHelp()
        {
            if (Scene != ShopScene.ArrivalInside)
            {
                return false;
            }

            _actions.StoryNext();
            return true;
        }

        public bool TrySkipStory()
        {
            if (Scene != ShopScene.ArrivalLetter && Scene != ShopScene.ArrivalDoor && Scene != ShopScene.ArrivalInside)
            {
                return false;
            }

            _actions.StorySkip();
            return true;
        }

        public bool TryTalk()
        {
            return Move(ShopScene.Knock, ShopScene.Door);
        }

        public bool TrySkipVisit()
        {
            if (Scene != ShopScene.Door && Scene != ShopScene.Counter)
            {
                return false;
            }

            ReachRequest();
            return true;
        }

        public bool TryAccept()
        {
            if (Scene != ShopScene.Request && Scene != ShopScene.Details)
            {
                return false;
            }

            _actions.Accept();
            return true;
        }

        public bool TryDetails()
        {
            return Move(ShopScene.Request, ShopScene.Details);
        }

        public bool TryCloseDetails()
        {
            return Move(ShopScene.Details, ShopScene.Request);
        }

        public bool TryLeaveRequest()
        {
            return Move(ShopScene.Request, ShopScene.Waiting);
        }

        public bool TryLeaveCard()
        {
            return Move(ShopScene.Details, ShopScene.Waiting);
        }

        public bool TryReturnToRequest()
        {
            return Move(ShopScene.Waiting, ShopScene.Request);
        }

        public bool TryContinue()
        {
            return Move(ShopScene.Underway, ShopScene.None);
        }

        public bool TrySkipHandover()
        {
            if (Scene != ShopScene.Handover)
            {
                return false;
            }

            EndHandover();
            return true;
        }

        public bool TryNextGuest()
        {
            if (Scene != ShopScene.Result || !KeepHistory())
            {
                return false;
            }

            _visitNow = true;
            _actions.NextOrder();
            return true;
        }

        public bool TryAgain()
        {
            if (Scene != ShopScene.Result || !KeepHistory())
            {
                return false;
            }

            MarkSeen();
            _actions.Replay();
            return true;
        }

        public bool TryRetryHistory()
        {
            return _history.Retry();
        }

        public bool TryHome()
        {
            if (Scene == ShopScene.None)
            {
                return false;
            }

            MapOpen = false;
            _actions.Home();
            return true;
        }

        public bool TryOpenMap()
        {
            if (MapOpen || (Scene != ShopScene.Knock && Scene != ShopScene.Waiting && Scene != ShopScene.Underway && Scene != ShopScene.Result))
            {
                return false;
            }

            Trail.Fill(_course.Order, _history);
            MapOpen = true;
            RecordNode = -1;
            NoteNode = -1;
            return true;
        }

        public bool TryLeaveMap()
        {
            if (!MapOpen)
            {
                return false;
            }

            RecordNode = -1;
            NoteNode = -1;
            MapOpen = false;
            return true;
        }

        public bool TryCloseMap()
        {
            if (!MapOpen)
            {
                return false;
            }

            if (RecordNode >= 0 || NoteNode >= 0)
            {
                RecordNode = -1;
                NoteNode = -1;
                return true;
            }

            MapOpen = false;
            return true;
        }

        public bool TryNode(int node)
        {
            if (!MapOpen || RecordNode >= 0 || node < 0 || node >= OrderTrail.Stretch)
            {
                return false;
            }

            TrailState state = Trail.Nodes[node].State;
            if (state == TrailState.Done || state == TrailState.Unscored)
            {
                RecordNode = node;
                NoteNode = -1;
                return true;
            }

            if (state == TrailState.Now || state == TrailState.Underway)
            {
                return TryMapGoal();
            }

            NoteNode = node;
            return true;
        }

        public bool TryMapGoal()
        {
            if (!MapOpen)
            {
                return false;
            }

            MapOpen = false;
            switch (Scene)
            {
                case ShopScene.Result:
                    return TryNextGuest();
                case ShopScene.Knock:
                    return TryTalk();
                case ShopScene.Waiting:
                    return TryReturnToRequest();
                case ShopScene.Underway:
                    return TryContinue();
                default:
                    return false;
            }
        }

        public bool Back()
        {
            if (MapOpen)
            {
                return TryCloseMap();
            }

            switch (Scene)
            {
                case ShopScene.None:
                    return false;
                case ShopScene.Details:
                    return TryCloseDetails();
                case ShopScene.Request:
                    return TryLeaveRequest();
                case ShopScene.Door:
                case ShopScene.Counter:
                    MarkSeen();
                    Go(ShopScene.Waiting);
                    return true;
                default:
                    _actions.Home();
                    return true;
            }
        }

        private void Sync()
        {
            PotionCourse course = _course;
            bool story = !course.OnOrder && !course.OnThird && !course.OnSecond && course.First.Screen == PotionScreen.Story;
            int card = story ? course.First.Card : -1;
            string order = course.OnOrder ? course.Order.Card.OrderId : null;
            OrderScreen screen = course.Order.Screen;
            if (card == _seenCard && string.Equals(order, _seenOrder, StringComparison.Ordinal) && screen == _seenScreen)
            {
                return;
            }

            _seenCard = card;
            _seenOrder = order;
            _seenScreen = screen;
            MapOpen = false;
            RecordNode = -1;
            NoteNode = -1;
            Go(Opening(story, card));
            _entered = false;
            _visitNow = false;
        }

        private ShopScene Opening(bool story, int card)
        {
            if (story)
            {
                return card <= 1 ? ShopScene.ArrivalLetter : card < FirstPotion.Cards ? ShopScene.ArrivalDoor : ShopScene.ArrivalInside;
            }

            if (!_course.OnOrder)
            {
                return ShopScene.None;
            }

            OrderCard order = _course.Order.Card;
            switch (_course.Order.Screen)
            {
                case OrderScreen.Request:
                    if (!Staged)
                    {
                        return ShopScene.None;
                    }

                    if (_visitNow)
                    {
                        return ShopScene.Door;
                    }

                    return _visits.Seen(VisitMark.Request, order.OrderId, order.Revision) ? ShopScene.Request : ShopScene.Knock;
                case OrderScreen.Result:
                    return !Staged || _visits.Seen(VisitMark.Handover, order.OrderId, order.Revision) ? ShopScene.Result : ShopScene.Handover;
                case OrderScreen.Field:
                case OrderScreen.BatchResult:
                case OrderScreen.Ritual:
                    return _entered ? ShopScene.Underway : ShopScene.None;
                default:
                    return ShopScene.None;
            }
        }

        private bool KeepHistory()
        {
            PotionOrder order = _course.Order;
            if (!_course.OnOrder || order.Phase != OrderPhase.Result || !order.Sealed || order.SaveFailed)
            {
                return true;
            }

            if (ReferenceEquals(_keptCard, order.Card) && _keptTotal == order.TotalStars)
            {
                return !_history.SaveFailed;
            }

            _keptCard = order.Card;
            _keptTotal = order.TotalStars;
            return _history.Record(order.Card.OrderId, order.Card.Revision, order.Stars) != HistoryWrite.Failed;
        }

        private void ReachRequest()
        {
            MarkSeen();
            Go(ShopScene.Request);
        }

        private void EndHandover()
        {
            OrderCard order = _course.Order.Card;
            _visits.Mark(VisitMark.Handover, order.OrderId, order.Revision);
            Go(ShopScene.Result);
        }

        private void MarkSeen()
        {
            OrderCard order = _course.Order.Card;
            _visits.Mark(VisitMark.Request, order.OrderId, order.Revision);
        }

        private bool Move(ShopScene from, ShopScene to)
        {
            if (Scene != from)
            {
                return false;
            }

            Go(to);
            return true;
        }

        private void Go(ShopScene scene)
        {
            if (scene == Scene)
            {
                return;
            }

            Scene = scene;
            Time = 0f;
            SceneChanged?.Invoke(scene);
        }
    }
}
