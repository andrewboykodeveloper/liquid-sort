using System;

namespace LiquidSort.Core
{
    public interface IPathFacts
    {
        void LessonStarted(string lesson, string attempt);

        void LessonCompleted(string lesson, string attempt, int moves);

        void HintShown(string where, int brew);

        void MixesOpened(string where, int brew, bool required);

        void OrderAccepted(string order, int number);

        void BrewStarted(string order, int brew);

        void BrewWon(string order, int brew, int moves, int hints, int stars);

        void BrewRestarted(string order, int brew, int moves, int hints);

        void RitualStarted(string order);

        void OrderSealed(string order, int stars, int totalStars);

        void SaveRecovered(string save, LessonLoad outcome);
    }

    public sealed class WrittenFact
    {
        private Action _waiting;

        public void After(bool failed, Action tell)
        {
            if (failed)
            {
                _waiting = tell;
                return;
            }

            tell();
        }

        public void Retried(bool written)
        {
            if (!written || _waiting == null)
            {
                return;
            }

            Action tell = _waiting;
            _waiting = null;
            tell();
        }
    }
}
