using System;
using UnityEngine;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace Game.Ads.Yandex
{
    public sealed class YandexRewarded : IRewardedAds
    {
        public const string DemoUnit = "demo-rewarded-yandex";

        private RewardedAdLoader _loader;
        private int _request;

#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register()
        {
            AdsBackends.Rewarded = () => new YandexRewarded();
        }
#endif

        public string Name => "Yandex Mobile Ads Unity Lite 8.6.0, " + DemoUnit;

        public void SetConsent(bool allowed)
        {
            YandexAds.SetUserConsent(allowed);
            YandexAds.SetLocationTracking(false);
        }

        public void Load(Action<IRewardedAd> loaded, Action<string> failed)
        {
            int request = ++_request;
            _loader ??= new RewardedAdLoader();
            _loader.LoadAd(new AdRequest(DemoUnit),
                ad =>
                {
                    if (request == _request)
                    {
                        loaded(new Ad(ad));
                    }
                    else
                    {
                        ad.Destroy();
                    }
                },
                args =>
                {
                    if (request == _request)
                    {
                        failed(args.Message);
                    }
                });
        }

        public void Cancel()
        {
            _request++;
            _loader?.CancelLoading();
        }

        private sealed class Ad : IRewardedAd
        {
            private readonly RewardedAd _ad;
            private Action<AdEvent> _report;

            public Ad(RewardedAd ad)
            {
                _ad = ad;
            }

            public void Show(Action<AdEvent> report)
            {
                _report = report;
                _ad.OnAdShown += Shown;
                _ad.OnRewarded += Rewarded;
                _ad.OnAdDismissed += Dismissed;
                _ad.OnAdFailedToShow += FailedToShow;
                _ad.Show();
            }

            public void Destroy()
            {
                _ad.OnAdShown -= Shown;
                _ad.OnRewarded -= Rewarded;
                _ad.OnAdDismissed -= Dismissed;
                _ad.OnAdFailedToShow -= FailedToShow;
                _report = null;
                _ad.Destroy();
            }

            private void Shown(object sender, EventArgs e)
            {
                _report?.Invoke(AdEvent.Shown);
            }

            private void Rewarded(object sender, Reward reward)
            {
                _report?.Invoke(AdEvent.Rewarded);
            }

            private void Dismissed(object sender, EventArgs e)
            {
                _report?.Invoke(AdEvent.Dismissed);
            }

            private void FailedToShow(object sender, AdFailureEventArgs e)
            {
                Debug.Log("AdDemo: the SDK could not show the ad: " + e.Message);
                _report?.Invoke(AdEvent.FailedToShow);
            }
        }
    }
}
