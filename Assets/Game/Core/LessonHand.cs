using System.Collections.Generic;

namespace LiquidSort.Core
{
    public enum HandReason
    {
        None,

        Teach,

        Wrong,

        Idle,

        Help,
    }

    public sealed class LessonHand
    {
        public const float IdleSeconds = 6f;

        private readonly HashSet<int> _teach;
        private readonly HashSet<int> _shown = new HashSet<int>();
        private int _step;
        private float _idle;

        public LessonHand(IEnumerable<int> teachSteps)
        {
            _teach = new HashSet<int>(teachSteps);
        }

        public int Shows { get; private set; }

        public int Target { get; private set; } = -1;

        public HandReason Reason { get; private set; }

        public void Enter(int step, int required)
        {
            if (step == _step)
            {
                return;
            }

            _step = step;
            _idle = 0f;
            if (_teach.Contains(step))
            {
                Auto(required, HandReason.Teach);
            }
        }

        public void Wrong(int required)
        {
            _idle = 0f;
            Auto(required, HandReason.Wrong);
        }

        public void Teach(int required)
        {
            _idle = 0f;
            Auto(required, HandReason.Teach);
        }

        public void Point(int required, HandReason reason)
        {
            _idle = 0f;
            Show(required, reason);
        }

        public void Wait(float seconds, int required)
        {
            if (_step <= 0 || required < 0)
            {
                return;
            }

            _idle += seconds;
            if (_idle >= IdleSeconds)
            {
                Auto(required, HandReason.Idle);
            }
        }

        public void Touch()
        {
            _idle = 0f;
        }

        public void Help(int required)
        {
            _idle = 0f;
            Show(required, HandReason.Help);
        }

        public void Reset()
        {
            _shown.Clear();
            _step = 0;
            _idle = 0f;
        }

        private void Auto(int required, HandReason reason)
        {
            if (_step <= 0 || required < 0 || !_shown.Add(_step))
            {
                return;
            }

            Show(required, reason);
        }

        private void Show(int required, HandReason reason)
        {
            if (required < 0)
            {
                return;
            }

            Target = required;
            Reason = reason;
            Shows++;
        }
    }
}
