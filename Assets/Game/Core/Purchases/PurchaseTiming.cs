using System;

namespace LiquidSort.Core
{
    public readonly struct PurchaseTiming
    {
        public PurchaseTiming(double refreshSeconds, double maxRefreshSeconds, double answerWaitSeconds)
        {
            if (!(refreshSeconds > 0) || !(maxRefreshSeconds >= refreshSeconds) || !(answerWaitSeconds > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(refreshSeconds), "PurchaseTiming: pauses above zero, the longest no shorter than the first");
            }

            RefreshSeconds = refreshSeconds;
            MaxRefreshSeconds = maxRefreshSeconds;
            AnswerWaitSeconds = answerWaitSeconds;
        }

        public double RefreshSeconds { get; }

        public double MaxRefreshSeconds { get; }

        public double AnswerWaitSeconds { get; }

        public bool Valid => RefreshSeconds > 0 && MaxRefreshSeconds >= RefreshSeconds && AnswerWaitSeconds > 0;

        public double PauseAfter(int failures)
        {
            double pause = RefreshSeconds;
            for (int i = 1; i < failures && pause < MaxRefreshSeconds; i++)
            {
                pause *= 2;
            }

            return Math.Min(pause, MaxRefreshSeconds);
        }
    }
}
