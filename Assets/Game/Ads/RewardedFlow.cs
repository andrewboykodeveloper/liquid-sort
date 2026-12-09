using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Ads
{
    public enum AdStatus
    {
        Idle,
        NoConsent,
        SwitchedOff,
        Loading,
        Showing,
        Closing,
        Rewarded,
        NoReward,
        Unavailable,
        NotWritten,
    }

    public sealed class RewardedFlow
    {
        public const int LoadTimeoutSeconds = 30;

        public const int RewardWaitSeconds = 3;

        private readonly IRewardedAds _ads;
        private readonly AdConsent _consent;
        private readonly ConfigClient _config;
        private readonly RewardLedger _ledger;
        private readonly Func<DateTime> _clock;
        private readonly HashSet<string> _shown = new HashSet<string>();

        private Attempt _current;
        private Attempt _last;
        private bool _sdkHeard;

        public RewardedFlow(IRewardedAds ads, AdConsent consent, ConfigClient config, RewardLedger ledger, Func<DateTime> clock)
        {
            _ads = ads;
            _consent = consent;
            _config = config;
            _ledger = ledger;
            _clock = clock;
            _consent.Changed += OnConsentChanged;
            if (_consent.Allowed)
            {
                Tell(true);
            }
        }

        public event Action Changed;

        public event Action<bool> Screen;

        private enum Stage
        {
            Loading,
            Showing,
            Closing,
            Over,
        }

        public AdStatus Status { get; private set; }

        public string Problem { get; private set; }

        public bool Busy => _current != null;

        public bool Start(string order)
        {
            if (_current != null)
            {
                return false;
            }

            if (!_consent.Allowed)
            {
                Set(AdStatus.NoConsent, null);
                return false;
            }

            if (!_config.RewardedAllowed)
            {
                Set(AdStatus.SwitchedOff, null);
                return false;
            }

            var attempt = new Attempt(Guid.NewGuid().ToString("N"), order, _clock());
            _current = attempt;
            Log(attempt, "requested for " + order);
            Set(AdStatus.Loading, null);
            _ads.Load(ad => Loaded(attempt, ad), reason => FailedToLoad(attempt, reason));
            return true;
        }

        public void Tick()
        {
            if (_current == null)
            {
                return;
            }

            DateTime now = _clock();
            if (_current.Stage == Stage.Loading && now - _current.Began > TimeSpan.FromSeconds(LoadTimeoutSeconds))
            {
                _ads.Cancel();
                Finish(AdStatus.Unavailable, "time-out");
            }
            else if (_current.Stage == Stage.Closing && now - _current.Closed > TimeSpan.FromSeconds(RewardWaitSeconds))
            {
                Finish(AdStatus.NoReward, null);
            }
        }

        private void Loaded(Attempt attempt, IRewardedAd ad)
        {
            if (attempt != _current || attempt.Stage != Stage.Loading)
            {
                ad.Destroy();
                Log(attempt, "came after its end and is destroyed unshown");
                return;
            }

            if (!_consent.Allowed || !_config.RewardedAllowed)
            {
                ad.Destroy();
                Finish(_consent.Allowed ? AdStatus.SwitchedOff : AdStatus.NoConsent, "stopped before the show");
                return;
            }

            attempt.Ad = ad;
            attempt.Stage = Stage.Showing;
            _shown.Add(attempt.Id);
            Set(AdStatus.Showing, null);
            attempt.HasScreen = true;
            Screen?.Invoke(true);
            ad.Show(e => Report(attempt, e));
        }

        private void FailedToLoad(Attempt attempt, string reason)
        {
            if (attempt == _current && attempt.Stage == Stage.Loading)
            {
                Finish(AdStatus.Unavailable, reason);
            }
        }

        private void Report(Attempt attempt, AdEvent e)
        {
            switch (e)
            {
                case AdEvent.Shown:
                    Log(attempt, "shown");
                    break;
                case AdEvent.Rewarded:
                    Reward(attempt);
                    break;
                case AdEvent.Dismissed:
                    if (attempt != _current || attempt.Stage != Stage.Showing)
                    {
                        return;
                    }

                    Log(attempt, "closed");
                    GiveScreenBack(attempt);
                    if (attempt.Result != null)
                    {
                        Finish(attempt.Result.Value, null);
                    }
                    else
                    {
                        attempt.Stage = Stage.Closing;
                        attempt.Closed = _clock();
                        Set(AdStatus.Closing, null);
                    }

                    break;
                case AdEvent.FailedToShow:
                    if (attempt == _current && attempt.Stage == Stage.Showing)
                    {
                        GiveScreenBack(attempt);
                        Finish(AdStatus.Unavailable, "the ad could not be shown");
                    }

                    break;
            }
        }

        private void Reward(Attempt attempt)
        {
            if (!_shown.Contains(attempt.Id))
            {
                Log(attempt, "a reward for an ad this run did not show is ignored");
                return;
            }

            GrantResult grant = _ledger.Grant(attempt.Id, attempt.Order);
            if (grant == GrantResult.AlreadyGranted)
            {
                Log(attempt, "a repeated reward grants nothing more");
                return;
            }

            AdStatus result = grant == GrantResult.Granted ? AdStatus.Rewarded : AdStatus.NotWritten;
            Log(attempt, grant == GrantResult.Granted ? "rewarded: one test credit for " + attempt.Order : "rewarded, and the credit could not be written");
            attempt.Result = result;
            if (attempt == _current && attempt.Stage == Stage.Closing)
            {
                Finish(result, null);
            }
            else if (attempt == _last && _current == null)
            {
                Set(result, null);
            }
            else
            {
                Changed?.Invoke();
            }
        }

        private void OnConsentChanged(AdChoice previous, AdChoice now)
        {
            if (now == AdChoice.Allowed)
            {
                Tell(true);
                return;
            }

            if (_sdkHeard)
            {
                Tell(false);
            }

            if (_current != null && _current.Stage == Stage.Loading)
            {
                _ads.Cancel();
                Finish(AdStatus.NoConsent, "revoked during the request");
            }
            else
            {
                Changed?.Invoke();
            }
        }

        private void Tell(bool allowed)
        {
            _ads.SetConsent(allowed);
            _sdkHeard = true;
            Debug.Log("AdDemo: the SDK is told the ad choice: " + (allowed ? "allowed" : "not allowed"));
        }

        private void GiveScreenBack(Attempt attempt)
        {
            if (attempt.HasScreen)
            {
                attempt.HasScreen = false;
                Screen?.Invoke(false);
            }
        }

        private void Finish(AdStatus status, string problem)
        {
            Attempt attempt = _current;
            attempt.Stage = Stage.Over;
            GiveScreenBack(attempt);
            attempt.Ad?.Destroy();
            attempt.Ad = null;
            _last = attempt;
            _current = null;
            Log(attempt, "ends " + status + (problem == null ? "" : ": " + problem));
            Set(status, problem);
        }

        private void Set(AdStatus status, string problem)
        {
            Status = status;
            Problem = problem;
            Changed?.Invoke();
        }

        private static void Log(Attempt attempt, string what)
        {
            Debug.Log("AdDemo: attempt " + attempt.Id.Substring(0, 8) + " " + what);
        }

        private sealed class Attempt
        {
            public Attempt(string id, string order, DateTime began)
            {
                Id = id;
                Order = order;
                Began = began;
            }

            public string Id { get; }

            public string Order { get; }

            public DateTime Began { get; }

            public Stage Stage { get; set; } = Stage.Loading;

            public DateTime Closed { get; set; }

            public IRewardedAd Ad { get; set; }

            public bool HasScreen { get; set; }

            public AdStatus? Result { get; set; }
        }
    }
}
