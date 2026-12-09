using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public enum CourseStart
    {
        Begin,
        Continue,
        Next,
        Repeat,
        Order,
    }

    public sealed class PotionCourse
    {
        public PotionCourse(ISaveStorage storage, bool sound)
        {
            First = new FirstPotion(storage, sound);
            Second = new SecondPotion(storage);
            Third = new ThirdPotion(storage);
            Order = new PotionOrder(storage);
            History = new OrderHistory(storage);
            Visits = new VisitLog(storage);
            Meetings = new FirstMeetings(storage);
            Coaching = new Coaching(Meetings);
            if (Order.Screen != OrderScreen.None)
            {
                First.Rest();
                Second.Rest();
                Third.Rest();
            }
            else if (Third.Screen != CauldronScreen.None)
            {
                First.Rest();
                Second.Rest();
            }
            else if (Second.Screen != BottleScreen.None)
            {
                First.Rest();
            }
        }

        public FirstPotion First { get; }

        public SecondPotion Second { get; }

        public ThirdPotion Third { get; }

        public PotionOrder Order { get; }

        public OrderHistory History { get; }

        public VisitLog Visits { get; }

        public FirstMeetings Meetings { get; }

        public Coaching Coaching { get; }

        public IPathFacts Facts { get; private set; }

        public bool OnOrder => Order.Screen != OrderScreen.None;

        public bool OnThird => !OnOrder && Third.Screen != CauldronScreen.None;

        public bool OnSecond => !OnOrder && !OnThird && Second.Screen != BottleScreen.None;

        public ILessonHost Lesson => OnOrder ? null : Third.OnLesson ? Third : Second.OnLesson ? Second : First.OnLesson ? First : (ILessonHost)null;

        public CourseStart StartKind
        {
            get
            {
                if (Order.Begun)
                {
                    return CourseStart.Continue;
                }

                if (Third.Phase == CauldronPhase.Result)
                {
                    return CourseStart.Order;
                }

                if (Third.Begun)
                {
                    return CourseStart.Continue;
                }

                if (Second.Phase == BottlePhase.Result)
                {
                    return CourseStart.Next;
                }

                if (Second.Begun)
                {
                    return CourseStart.Continue;
                }

                if (First.Phase == PotionPhase.Result)
                {
                    return CourseStart.Next;
                }

                return First.StartKind == PotionStart.Begin ? CourseStart.Begin : CourseStart.Continue;
            }
        }

        public void Report(IPathFacts facts)
        {
            Facts = facts;
            First.Facts = facts;
            Second.Facts = facts;
            Third.Facts = facts;
            Order.Facts = facts;
            facts?.SaveRecovered(FirstPotion.Key, First.Loaded);
            facts?.SaveRecovered(SecondPotion.Key, Second.Loaded);
            facts?.SaveRecovered(ThirdPotion.Key, Third.Loaded);
            facts?.SaveRecovered(PotionOrder.Key, Order.Loaded);
        }

        public void Begin()
        {
            if (OnOrder || OnThird || OnSecond || First.Screen != PotionScreen.Menu)
            {
                return;
            }

            if (Order.Begun)
            {
                Order.Continue();
            }
            else if (Third.Phase == CauldronPhase.Result)
            {
                Order.StartRequest();
            }
            else if (Third.Begun)
            {
                Third.Continue();
            }
            else if (Second.Phase == BottlePhase.Result)
            {
                Third.StartBrief();
            }
            else if (Second.Begun)
            {
                Second.Continue();
            }
            else if (First.Phase == PotionPhase.Result)
            {
                Second.StartIntro();
            }
            else
            {
                First.Begin();
            }
        }

        public void NextLesson()
        {
            if (First.Screen != PotionScreen.Result)
            {
                return;
            }

            First.Rest();
            if (!Second.Begun)
            {
                Second.StartIntro();
            }
            else if (Second.Phase == BottlePhase.Result)
            {
                Second.Repeat();
            }
            else
            {
                Second.Continue();
            }
        }

        public void NextAfterSecond()
        {
            if (Second.Screen != BottleScreen.Result)
            {
                return;
            }

            Second.Rest();
            if (!Third.Begun)
            {
                Third.StartBrief();
            }
            else if (Third.Phase == CauldronPhase.Result)
            {
                Third.Repeat();
            }
            else
            {
                Third.Continue();
            }
        }

        public void FirstOrderAfterThird()
        {
            if (Third.Screen != CauldronScreen.Result)
            {
                return;
            }

            Third.Rest();
            if (!Order.Begun)
            {
                Order.StartRequest();
            }
            else
            {
                Order.Continue();
            }
        }

        public void Home()
        {
            if (OnOrder)
            {
                Order.Home();
                return;
            }

            if (OnThird)
            {
                Third.Home();
                return;
            }

            if (OnSecond)
            {
                Second.Home();
                return;
            }

            First.Home();
        }

        public void Suspend()
        {
            First.Suspend();
            Second.Suspend();
            Third.Suspend();
            Order.Suspend();
        }
    }
}
