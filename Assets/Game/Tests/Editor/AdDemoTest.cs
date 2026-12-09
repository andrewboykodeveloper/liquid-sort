using System;
using System.Collections.Generic;
using System.Linq;
using Game.Ads;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LiquidSort.Tests.Editor
{
    public sealed class AdDemoTest
    {
        private const string App = "com.example.addemo";

        private const string Order = "demo-order";

        private MemoryStore _store;
        private Clock _clock;
        private FakeAds _ads;
        private FixtureTransport _fixture;
        private AdConsent _consent;
        private RewardLedger _ledger;
        private ConfigClient _config;
        private RewardedFlow _flow;
        private List<bool> _screen;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = false;
            _store = new MemoryStore();
            _clock = new Clock();
            _ads = new FakeAds();
            _fixture = new FixtureTransport();
            Build();
        }

        [Test]
        public void OneTapLoadsOneAdShowsItAndGrantsOneCredit()
        {
            AllowAndSwitchOn();
            Assert.That(_flow.Start(Order), Is.True);
            Assert.That(_ads.Loads, Is.EqualTo(1));
            FakeAd ad = _ads.Answer();
            Assert.That(ad.Shows, Is.EqualTo(1));
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Showing));
            ad.Report(AdEvent.Shown);
            ad.Report(AdEvent.Rewarded);
            Assert.That(_ledger.Credits, Is.EqualTo(1));
            ad.Report(AdEvent.Dismissed);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Rewarded));
            Assert.That(ad.Destroyed, Is.True);
            Assert.That(_screen, Is.EqualTo(new[] { true, false }), "the screen and the sound come back");
        }

        [Test]
        public void ARewardJustAfterTheCloseStillCounts()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.Dismissed);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Closing));
            Assert.That(ad.Destroyed, Is.False, "the ad waits for its reward");
            _clock.Advance(RewardedFlow.RewardWaitSeconds - 1);
            _flow.Tick();
            ad.Report(AdEvent.Rewarded);
            Assert.That(_ledger.Credits, Is.EqualTo(1));
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Rewarded));
            Assert.That(ad.Destroyed, Is.True);
        }

        [Test]
        public void ACloseWithoutARewardGrantsNothing()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.Dismissed);
            _clock.Advance(RewardedFlow.RewardWaitSeconds + 1);
            _flow.Tick();
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.NoReward));
            Assert.That(_ledger.Credits, Is.Zero);
            Assert.That(ad.Destroyed, Is.True);
        }

        [Test]
        public void ARepeatedRewardGrantsOnce()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            ad.Report(AdEvent.Rewarded);
            Assert.That(_ledger.Credits, Is.EqualTo(1));
        }

        [Test]
        public void QuickTapsStartOneAttempt()
        {
            AllowAndSwitchOn();
            Assert.That(_flow.Start(Order), Is.True);
            Assert.That(_flow.Start(Order), Is.False);
            Assert.That(_flow.Start("another-order"), Is.False, "nor does another order");
            Assert.That(_ads.Loads, Is.EqualTo(1));
            FakeAd ad = _ads.Answer();
            Assert.That(_flow.Start(Order), Is.False, "nor a tap during the show");
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            Assert.That(_ledger.CreditsFor(Order), Is.EqualTo(1));
            Assert.That(_ledger.CreditsFor("another-order"), Is.Zero, "the credit is the order's that the attempt began with");
        }

        [Test]
        public void ATimeOutEndsUnavailableAndALateAdIsDestroyedUnshown()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            _clock.Advance(RewardedFlow.LoadTimeoutSeconds + 1);
            _flow.Tick();
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Unavailable));
            Assert.That(_ads.Cancels, Is.EqualTo(1));
            FakeAd late = _ads.Answer();
            Assert.That(late.Shows, Is.Zero);
            Assert.That(late.Destroyed, Is.True);
            late.Report(AdEvent.Rewarded);
            Assert.That(_ledger.Credits, Is.Zero, "a reward of an ad never shown counts for nothing");
        }

        [Test]
        public void NoFillEndsUnavailable()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            _ads.Fail("no fill");
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Unavailable));
            Assert.That(_flow.Problem, Is.EqualTo("no fill"));
            Assert.That(_flow.Start(Order), Is.True, "the game goes on, and a new attempt may start");
        }

        [Test]
        public void AFailedShowGivesTheScreenBack()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.FailedToShow);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Unavailable));
            Assert.That(ad.Destroyed, Is.True);
            Assert.That(_screen, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void ARestartKeepsTheCreditAndItsMark()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            Build();
            Assert.That(_ledger.Credits, Is.EqualTo(1));
            Assert.That(_consent.Allowed, Is.True);
            Assert.That(_config.RewardedAllowed, Is.True, "the cached config holds while fresh");
        }

        [Test]
        public void ARewardThatCannotBeWrittenGrantsNothing()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            _store.Failing = true;
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.NotWritten));
            Assert.That(_ledger.Credits, Is.Zero);
            _store.Failing = false;
            Build();
            Assert.That(_ledger.Credits, Is.Zero, "nothing half written");
        }

        [Test]
        public void TheLedgerGrantsAnAttemptOnce()
        {
            Assert.That(_ledger.Grant("a1", Order), Is.EqualTo(GrantResult.Granted));
            Assert.That(_ledger.Grant("a1", Order), Is.EqualTo(GrantResult.AlreadyGranted));
            Assert.That(new RewardLedger(_store).Grant("a1", Order), Is.EqualTo(GrantResult.AlreadyGranted), "after a restart too");
            Assert.That(_ledger.Credits, Is.EqualTo(1));
        }

        [Test]
        public void TheSdkHearsNothingBeforeAChoiceOrAfterARefusal()
        {
            SwitchOn();
            Assert.That(_flow.Start(Order), Is.False);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.NoConsent));
            _consent.Set(AdChoice.Denied);
            Assert.That(_flow.Start(Order), Is.False);
            Build();
            Assert.That(_flow.Start(Order), Is.False);
            Assert.That(_ads.Calls, Is.Empty, "no consent call, no request");
        }

        [Test]
        public void AnAllowReachesTheSdkBeforeTheFirstRequest()
        {
            SwitchOn();
            _consent.Set(AdChoice.Allowed);
            _flow.Start(Order);
            Assert.That(_ads.Calls, Is.EqualTo(new[] { "consent True", "load" }));
        }

        [Test]
        public void AStartWithAnAllowTellsTheSdkFirst()
        {
            _consent.Set(AdChoice.Allowed);
            _ads.Calls.Clear();
            Build();
            Assert.That(_ads.Calls, Is.EqualTo(new[] { "consent True" }), "at every start, before any request");
        }

        [Test]
        public void ARevokeTellsTheSdkAndEndsARequestUnused()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            _consent.Set(AdChoice.Denied);
            Assert.That(_ads.Calls, Is.EqualTo(new[] { "consent True", "load", "consent False", "cancel" }));
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.NoConsent));
            FakeAd late = _ads.Answer();
            Assert.That(late.Shows, Is.Zero);
            Assert.That(late.Destroyed, Is.True);
            Assert.That(_flow.Start(Order), Is.False);
        }

        [Test]
        public void TheAdChoiceIsKeptApartFromTheAnalyticsChoice()
        {
            _consent.Set(AdChoice.Allowed);
            Assert.That(_store.Files.Keys, Is.EquivalentTo(new[] { "ad-consent.txt" }));
            Assert.That(new AdConsent(_store).Choice, Is.EqualTo(AdChoice.Allowed));
        }

        [Test]
        public void TheBuildsOwnValueIsOffWithoutANetwork()
        {
            _consent.Set(AdChoice.Allowed);
            _fixture.Served = FetchResult.Failed("no network");
            _config.Fetch();
            Assert.That(_config.RewardedAllowed, Is.False);
            Assert.That(_flow.Start(Order), Is.False);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.SwitchedOff));
            Assert.That(_ads.Loads, Is.Zero);
        }

        [Test]
        public void OffThenOnThenARewardThenOffBlocksTheNextRequest()
        {
            _consent.Set(AdChoice.Allowed);
            Assert.That(_flow.Start(Order), Is.False, "false, the build's own value");
            Serve(1, true);
            Assert.That(_flow.Start(Order), Is.True, "true");
            FakeAd ad = _ads.Answer();
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            Assert.That(_ledger.Credits, Is.EqualTo(1), "a valid reward");
            Serve(2, false);
            Assert.That(_flow.Start(Order), Is.False, "false again");
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.SwitchedOff));
            Assert.That(_ads.Loads, Is.EqualTo(1), "the new request is blocked");
        }

        [Test]
        public void ASwitchOffBeforeTheShowDestroysTheAdUnshown()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            Serve(2, false);
            FakeAd ad = _ads.Answer();
            Assert.That(ad.Shows, Is.Zero);
            Assert.That(ad.Destroyed, Is.True);
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.SwitchedOff));
        }

        [Test]
        public void AShowUnderWayEndsAsTheSdkShowsItAndItsRewardCounts()
        {
            AllowAndSwitchOn();
            _flow.Start(Order);
            FakeAd ad = _ads.Answer();
            Serve(2, false);
            ad.Report(AdEvent.Rewarded);
            ad.Report(AdEvent.Dismissed);
            Assert.That(_ledger.Credits, Is.EqualTo(1));
            Assert.That(_flow.Status, Is.EqualTo(AdStatus.Rewarded));
        }

        [Test]
        public void AValidConfigIsAppliedOnceAndCached()
        {
            Serve(1, true);
            Assert.That(_config.Activations, Is.EqualTo(1));
            Assert.That(_config.RewardedAllowed, Is.True);
            Assert.That(_store.Files.ContainsKey("config-cache.txt"), Is.True);
            Build();
            Assert.That(_config.Active.Revision, Is.EqualTo(1), "the next start begins from the cache");
            Assert.That(_config.RewardedAllowed, Is.True);
        }

        [Test]
        public void ErrorsAndTimeOutsChangeNothing()
        {
            Serve(1, true);
            foreach (string problem in new[] { "time-out", "no answer", "HTTP 500" })
            {
                _clock.Advance(ConfigClient.MinIntervalSeconds * 2);
                _fixture.Served = FetchResult.Failed(problem);
                Assert.That(_config.Fetch(), Is.True);
                Assert.That(_config.LastProblem, Is.EqualTo(problem));
                Assert.That(_config.Active.Revision, Is.EqualTo(1));
            }

            Assert.That(_config.RewardedAllowed, Is.True);
        }

        [Test]
        public void ConfigsOfAnotherKindAreRefused()
        {
            var cases = new Dictionary<string, string>
            {
                ["environment"] = Body(1, true, environment: "production"),
                ["game"] = Body(1, true, app: "com.example.other"),
                ["platform"] = Body(1, true, platform: "ios"),
                ["schema_version"] = Body(1, true, schema: "2"),
                ["out of the range"] = Body(1, true, min: 5, max: 9),
                ["low to high"] = Body(1, true, min: 9, max: 5),
                ["revision"] = Body(0, true),
                ["is not true or false"] = Body(1, true).Replace("\"rewarded_ads_enabled\":true", "\"rewarded_ads_enabled\":\"true\""),
                ["not in the schema"] = Body(1, true).Replace("\"experiments\":[]", "\"experiments\":[],\"extra\":1"),
                ["flag"] = Body(1, true).Replace("{\"rewarded_ads_enabled\":true}", "{\"rewarded_ads_enabled\":true,\"banners\":true}"),
                ["whole number"] = Body(1, true).Replace("\"revision\":1", "\"revision\":1.5"),
                ["not JSON"] = Body(1, true) + ",",
                ["no rewarded_ads_enabled"] = Body(1, true).Replace("\"rewarded_ads_enabled\":true", "\"shop_offers_enabled\":true"),
                ["experiments"] = Body(1, true).Replace("\"experiments\":[]", "\"experiments\":{}"),
            };
            foreach (KeyValuePair<string, string> c in cases)
            {
                Assert.That(AdsConfig.Read(c.Value, Expected(), out string problem), Is.Null, c.Key);
                Assert.That(problem, Does.Contain(c.Key), c.Key);
            }

            Assert.That(AdsConfig.Read(Body(1, true), Expected(), out _), Is.Not.Null);
        }

        [Test]
        public void RevisionsGoOnlyUp()
        {
            Serve(2, true);
            Serve(1, false);
            Assert.That(_config.LastProblem, Does.Contain("older"));
            Assert.That(_config.Active.Revision, Is.EqualTo(2));
            Serve(2, false);
            Assert.That(_config.LastProblem, Does.Contain("other content"));
            Assert.That(_config.RewardedAllowed, Is.True);
            Serve(3, false);
            Assert.That(_config.RewardedAllowed, Is.False, "a rollback is a new, higher revision");
            Assert.That(_config.Activations, Is.EqualTo(2));
        }

        [Test]
        public void AnEqualRevisionWithTheSameContentRefreshesWithoutApplyingAgain()
        {
            Serve(1, true);
            _clock.Advance(3600 * 23);
            string reordered = "{\"experiments\":[],\"features\":{\"rewarded_ads_enabled\":true},\"revision\":1,\"platform\":\"android\",\"app_id\":\"" + App +
                "\",\"environment\":\"test\",\"schema_version\":1,\"min_build_number\":1,\"max_build_number\":1000}";
            _fixture.Served = FetchResult.Ok(reordered, null);
            _config.Fetch();
            Assert.That(_config.LastProblem, Is.Null);
            Assert.That(_config.Activations, Is.EqualTo(1), "not applied again");
            _clock.Advance(3600 * 2);
            Assert.That(_config.RewardedAllowed, Is.True, "fresh from the refresh");
        }

        [Test]
        public void ThreeOhFourRefreshesOnlyAValidCache()
        {
            _fixture.Served = FetchResult.NotModified();
            _config.Fetch();
            Assert.That(_config.LastProblem, Does.Contain("304"));
            Assert.That(_config.Active, Is.Null);

            Serve(1, true);
            Assert.That(_fixture.LastETag, Is.Null, "no cache, so no ETag");
            _clock.Advance(3600 * 25);
            Assert.That(_config.RewardedAllowed, Is.False, "out of date after 24 hours");
            _fixture.Served = FetchResult.NotModified();
            Assert.That(_config.Fetch(), Is.True);
            Assert.That(_fixture.LastETag, Is.EqualTo("\"r1\""), "the cache's ETag goes with the request");
            Assert.That(_config.RewardedAllowed, Is.True, "304 made it fresh again");
            Assert.That(_config.Activations, Is.EqualTo(1));
        }

        [Test]
        public void TheConfigIsFreshFor24Hours()
        {
            Serve(1, true);
            _clock.Advance(3600 * 24 - 1);
            Assert.That(_config.RewardedAllowed, Is.True);
            _clock.Advance(2);
            Assert.That(_config.RewardedAllowed, Is.False);
            Assert.That(_config.Active.Revision, Is.EqualTo(1), "kept, but it allows nothing");
        }

        [Test]
        public void AConfigThatCannotBeWrittenIsNotApplied()
        {
            Serve(1, true);
            _store.Failing = true;
            Serve(2, false);
            Assert.That(_config.LastProblem, Does.Contain("not applied"));
            Assert.That(_config.Active.Revision, Is.EqualTo(1));
            Assert.That(_config.RewardedAllowed, Is.True);
        }

        [Test]
        public void AnAnswerOver64KiBIsRefused()
        {
            string body = Body(1, true).Replace("\"app_id\"", "\"pad\":\"" + new string('x', AdsConfig.MaxBytes) + "\",\"app_id\"");
            Assert.That(AdsConfig.Read(body, Expected(), out string problem), Is.Null);
            Assert.That(problem, Does.Contain("64 KiB"));
        }

        [Test]
        public void OneRequestAtATimeAnd900SecondsBetween()
        {
            var slow = new SlowTransport();
            _config = new ConfigClient(slow, _store, Expected(), () => _clock.Now, () => 1.0);
            Assert.That(_config.Fetch(), Is.True);
            Assert.That(_config.Fetch(test: true), Is.False, "one at a time, even for the test button");
            slow.Answer(FetchResult.Ok(Body(1, true), null));
            _clock.Advance(ConfigClient.MinIntervalSeconds - 1);
            Assert.That(_config.Fetch(), Is.False);
            _clock.Advance(1);
            Assert.That(_config.Fetch(), Is.True);
            slow.Answer(FetchResult.Failed("time-out"));
            _clock.Advance(ConfigClient.MinIntervalSeconds);
            Assert.That(_config.Fetch(), Is.False, "a little later after a failure");
            _clock.Advance(ConfigClient.MinIntervalSeconds / 10);
            Assert.That(_config.Fetch(), Is.True);
            Assert.That(slow.Requests, Is.EqualTo(3));
        }

        [Test]
        public void NoAddressMeansNoRequest()
        {
            _config = new ConfigClient(null, _store, Expected(), () => _clock.Now, () => 0.0);
            Assert.That(_config.Fetch(), Is.False);
            Assert.That(_config.LastProblem, Does.Contain("no address"));
            Assert.That(_config.RewardedAllowed, Is.False);
        }

        [Test]
        public void OnlyHttpsIsAnAddress()
        {
            Assert.Throws<ArgumentException>(() => new WebConfigTransport("http://example.com/config.json"));
            Assert.DoesNotThrow(() => new WebConfigTransport("https://example.com/config.json"));
        }

        [Test]
        public void TheJsonReaderIsStrict()
        {
            foreach (string bad in new[] { "{\"a\":1,}", "[1,]", "{\"a\":1,\"a\":2}", "{\"a\":1} x", "{'a':1}", "{\"a\":01}", "{\"a\":\"\\q\"}", "", "{\"a\":tru}" })
            {
                Assert.Throws<FormatException>(() => Json.Parse(bad), bad);
            }

            object value = Json.Parse(" {\"b\": [1, 2.5, true, null], \"a\": \"x\\u0041\"} ");
            Assert.That(Json.Canonical(value), Is.EqualTo("{\"a\":\"xA\",\"b\":[1,2.5,true,null]}"));
        }

        private void Build()
        {
            _consent = new AdConsent(_store);
            _ledger = new RewardLedger(_store);
            _config = new ConfigClient(_fixture, _store, Expected(), () => _clock.Now, () => 0.0);
            _flow = new RewardedFlow(_ads, _consent, _config, _ledger, () => _clock.Now);
            _screen = new List<bool>();
            _flow.Screen += taken => _screen.Add(taken);
        }

        private void AllowAndSwitchOn()
        {
            _consent.Set(AdChoice.Allowed);
            SwitchOn();
        }

        private void SwitchOn()
        {
            Serve((_config.Active?.Revision ?? 0) + 1, true);
            Assert.That(_config.RewardedAllowed, Is.True);
        }

        private void Serve(int revision, bool rewarded)
        {
            _fixture.Served = FetchResult.Ok(Body(revision, rewarded), "\"r" + revision + "\"");
            Assert.That(_config.Fetch(test: true), Is.True);
        }

        private static ConfigExpectation Expected()
        {
            return new ConfigExpectation(App, "test", 500);
        }

        private static string Body(int revision, bool rewarded, string environment = "test", string app = App, string platform = "android",
            string schema = "1", int min = 1, int max = 1000)
        {
            return "{\"schema_version\":" + schema + ",\"environment\":\"" + environment + "\",\"app_id\":\"" + app + "\",\"platform\":\"" + platform +
                "\",\"revision\":" + revision + ",\"min_build_number\":" + min + ",\"max_build_number\":" + max +
                ",\"features\":{\"rewarded_ads_enabled\":" + (rewarded ? "true" : "false") + "},\"experiments\":[]}";
        }

        private sealed class MemoryStore : IAdDemoStore
        {
            public Dictionary<string, string> Files { get; } = new Dictionary<string, string>();

            public bool Failing { get; set; }

            public string Read(string name)
            {
                return Files.TryGetValue(name, out string text) ? text : null;
            }

            public bool Write(string name, string text)
            {
                if (Failing)
                {
                    return false;
                }

                Files[name] = text;
                return true;
            }
        }

        private sealed class Clock
        {
            public DateTime Now { get; private set; } = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

            public void Advance(double seconds)
            {
                Now = Now.AddSeconds(seconds);
            }
        }

        private sealed class FakeAds : IRewardedAds
        {
            private Action<IRewardedAd> _loaded;
            private Action<string> _failed;

            public List<string> Calls { get; } = new List<string>();

            public int Loads => Calls.Count(c => c == "load");

            public int Cancels => Calls.Count(c => c == "cancel");

            public string Name => "fake";

            public void SetConsent(bool allowed)
            {
                Calls.Add("consent " + allowed);
            }

            public void Load(Action<IRewardedAd> loaded, Action<string> failed)
            {
                Calls.Add("load");
                _loaded = loaded;
                _failed = failed;
            }

            public void Cancel()
            {
                Calls.Add("cancel");
            }

            public FakeAd Answer()
            {
                var ad = new FakeAd();
                _loaded(ad);
                return ad;
            }

            public void Fail(string reason)
            {
                _failed(reason);
            }
        }

        private sealed class FakeAd : IRewardedAd
        {
            private Action<AdEvent> _report;

            public int Shows { get; private set; }

            public bool Destroyed { get; private set; }

            public void Show(Action<AdEvent> report)
            {
                Shows++;
                _report = report;
            }

            public void Destroy()
            {
                Destroyed = true;
            }

            public void Report(AdEvent e)
            {
                _report?.Invoke(e);
            }
        }

        private sealed class SlowTransport : IConfigTransport
        {
            private Action<FetchResult> _done;

            public int Requests { get; private set; }

            public void Fetch(string etag, Action<FetchResult> done)
            {
                Requests++;
                _done = done;
            }

            public void Answer(FetchResult result)
            {
                Action<FetchResult> done = _done;
                _done = null;
                done(result);
            }
        }
    }
}
