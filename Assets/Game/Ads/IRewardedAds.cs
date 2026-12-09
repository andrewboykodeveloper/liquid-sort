using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Game.Ads
{
    public enum AdEvent
    {
        Shown,
        Rewarded,
        Dismissed,
        FailedToShow,
    }

    public interface IRewardedAds
    {
        string Name { get; }

        void SetConsent(bool allowed);

        void Load(Action<IRewardedAd> loaded, Action<string> failed);

        void Cancel();
    }

    public interface IRewardedAd
    {
        void Show(Action<AdEvent> report);

        void Destroy();
    }

    [NoAutoStaticsCleanup]
    public static class AdsBackends
    {
        public static Func<IRewardedAds> Rewarded { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Rewarded = null;
        }
    }
}
