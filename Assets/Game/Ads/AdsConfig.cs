using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Game.Ads
{
    public sealed class ConfigExpectation
    {
        public ConfigExpectation(string appId, string environment, int buildNumber)
        {
            AppId = appId;
            Environment = environment;
            BuildNumber = buildNumber;
        }

        public string AppId { get; }

        public string Environment { get; }

        public string Platform => "android";

        public int BuildNumber { get; }
    }

    public sealed class AdsConfig
    {
        public const int SchemaVersion = 1;

        public const int MaxBytes = 64 * 1024;

        private AdsConfig(int revision, bool rewardedAdsEnabled, string content)
        {
            Revision = revision;
            RewardedAdsEnabled = rewardedAdsEnabled;
            Content = content;
        }

        public int Revision { get; }

        public bool RewardedAdsEnabled { get; }

        public string Content { get; }

        public static AdsConfig Read(string body, ConfigExpectation expected, out string problem)
        {
            problem = Problem(body, expected, out AdsConfig config);
            return problem == null ? config : null;
        }

        private static string Problem(string body, ConfigExpectation expected, out AdsConfig config)
        {
            config = null;
            if (body == null)
            {
                return "no body";
            }

            if (Encoding.UTF8.GetByteCount(body) > MaxBytes)
            {
                return "over 64 KiB";
            }

            object parsed;
            try
            {
                parsed = Json.Parse(body);
            }
            catch (FormatException e)
            {
                return "not JSON: " + e.Message;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                return "not an object";
            }

            string[] keys = { "schema_version", "environment", "app_id", "platform", "revision", "min_build_number", "max_build_number", "features", "experiments" };
            string unknown = root.Keys.FirstOrDefault(k => !keys.Contains(k));
            if (unknown != null)
            {
                return "the key " + unknown + " is not in the schema";
            }

            string missing = keys.FirstOrDefault(k => !root.ContainsKey(k));
            if (missing != null)
            {
                return "no " + missing;
            }

            if (Int(root, "schema_version") != SchemaVersion)
            {
                return "schema_version is not " + SchemaVersion;
            }

            if (Text(root, "environment") != expected.Environment)
            {
                return "another environment";
            }

            if (Text(root, "app_id") != expected.AppId)
            {
                return "another game";
            }

            if (Text(root, "platform") != expected.Platform)
            {
                return "another platform";
            }

            int? revision = Int(root, "revision");
            if (revision == null || revision < 1)
            {
                return "revision is not a whole number from 1";
            }

            int? min = Int(root, "min_build_number");
            int? max = Int(root, "max_build_number");
            if (min == null || max == null || min < 0 || max < min)
            {
                return "the build range is not whole numbers from low to high";
            }

            if (expected.BuildNumber < min || expected.BuildNumber > max)
            {
                return "this build is out of the range";
            }

            if (!(root["features"] is Dictionary<string, object> features))
            {
                return "features is not an object";
            }

            string[] flags = { "rewarded_ads_enabled", "interstitial_ads_enabled", "shop_offers_enabled", "cloud_save_enabled", "local_reminders_enabled" };
            string flag = features.Keys.FirstOrDefault(k => !flags.Contains(k));
            if (flag != null)
            {
                return "the flag " + flag + " is not in the schema";
            }

            string notBool = features.FirstOrDefault(f => !(f.Value is bool)).Key;
            if (notBool != null)
            {
                return notBool + " is not true or false";
            }

            if (!features.ContainsKey("rewarded_ads_enabled"))
            {
                return "no rewarded_ads_enabled";
            }

            if (!(root["experiments"] is List<object>))
            {
                return "experiments is not a list";
            }

            config = new AdsConfig(revision.Value, (bool)features["rewarded_ads_enabled"], Json.Canonical(root));
            return null;
        }

        private static int? Int(Dictionary<string, object> map, string key)
        {
            return map[key] is double d && d == Math.Floor(d) && d >= int.MinValue && d <= int.MaxValue ? (int)d : (int?)null;
        }

        private static string Text(Dictionary<string, object> map, string key)
        {
            return map[key] as string;
        }
    }

    public enum FetchStatus
    {
        Ok,
        NotModified,
        Failed,
    }

    public sealed class FetchResult
    {
        private FetchResult(FetchStatus status, string body, string etag, string problem)
        {
            Status = status;
            Body = body;
            ETag = etag;
            Problem = problem;
        }

        public FetchStatus Status { get; }

        public string Body { get; }

        public string ETag { get; }

        public string Problem { get; }

        public static FetchResult Ok(string body, string etag)
        {
            return new FetchResult(FetchStatus.Ok, body, etag, null);
        }

        public static FetchResult NotModified()
        {
            return new FetchResult(FetchStatus.NotModified, null, null, null);
        }

        public static FetchResult Failed(string problem)
        {
            return new FetchResult(FetchStatus.Failed, null, null, problem);
        }
    }

    public interface IConfigTransport
    {
        void Fetch(string etag, Action<FetchResult> done);
    }

    public sealed class ConfigClient
    {
        public const int MinIntervalSeconds = 900;

        public const int TimeoutSeconds = 5;

        public const int StartWaitSeconds = 2;

        public const int FreshHours = 24;

        private const string CacheFile = "config-cache.txt";

        private const string AttemptFile = "config-attempt.txt";

        private readonly IConfigTransport _transport;
        private readonly IAdDemoStore _store;
        private readonly ConfigExpectation _expected;
        private readonly Func<DateTime> _clock;
        private readonly Func<double> _jitter;

        private AdsConfig _cached;
        private string _cacheBody;
        private string _etag;
        private DateTime _received;
        private DateTime _lastAttempt;
        private int _failures;

        public ConfigClient(IConfigTransport transport, IAdDemoStore store, ConfigExpectation expected, Func<DateTime> clock, Func<double> jitter)
        {
            _transport = transport;
            _store = store;
            _expected = expected;
            _clock = clock;
            _jitter = jitter;
            LoadCache();
            string attempt = store.Read(AttemptFile);
            if (long.TryParse(attempt?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks) && ticks > 0)
            {
                _lastAttempt = new DateTime(ticks, DateTimeKind.Utc);
            }
        }

        public event Action<AdsConfig> Applied;

        public AdsConfig Active { get; private set; }

        public bool InFlight { get; private set; }

        public int Activations { get; private set; }

        public string LastProblem { get; private set; }

        public bool Fresh => Active != null && _clock() - _received < TimeSpan.FromHours(FreshHours);

        public bool RewardedAllowed => Fresh && Active.RewardedAdsEnabled;

        public bool Fetch(bool test = false)
        {
            if (_transport == null)
            {
                LastProblem = "no address, so no request";
                return false;
            }

            DateTime now = _clock();
            if (InFlight || (!test && _lastAttempt != default && now - _lastAttempt < NextInterval()))
            {
                return false;
            }

            InFlight = true;
            _lastAttempt = now;
            _store.Write(AttemptFile, now.Ticks.ToString(CultureInfo.InvariantCulture));
            _transport.Fetch(_cached != null ? _etag : null, Receive);
            return true;
        }

        private TimeSpan NextInterval()
        {
            double spread = _failures > 0 ? 1 + 0.1 * Math.Max(0, Math.Min(1, _jitter())) : 1;
            return TimeSpan.FromSeconds(MinIntervalSeconds * spread);
        }

        private void Receive(FetchResult result)
        {
            InFlight = false;
            DateTime now = _clock();
            switch (result.Status)
            {
                case FetchStatus.Failed:
                    Refuse(result.Problem);
                    return;
                case FetchStatus.NotModified:
                    if (_cached == null)
                    {
                        _etag = null;
                        Refuse("304 with no cache: the next answer must be whole");
                        return;
                    }

                    Refresh(_cacheBody, _etag, now);
                    return;
            }

            AdsConfig config = AdsConfig.Read(result.Body, _expected, out string problem);
            if (config == null)
            {
                Refuse("refused: " + problem);
                return;
            }

            if (_cached != null && config.Revision < _cached.Revision)
            {
                Refuse("refused: revision " + config.Revision + " is older than " + _cached.Revision);
                return;
            }

            if (_cached != null && config.Revision == _cached.Revision)
            {
                if (config.Content != _cached.Content)
                {
                    Refuse("refused: revision " + config.Revision + " with other content");
                    return;
                }

                Refresh(result.Body, result.ETag ?? _etag, now);
                return;
            }

            if (!WriteCache(result.Body, result.ETag, now))
            {
                Refuse("the cache could not be written, so the config is not applied");
                return;
            }

            _cached = config;
            _cacheBody = result.Body;
            _etag = result.ETag;
            _received = now;
            _failures = 0;
            LastProblem = null;
            Active = config;
            Activations++;
            Applied?.Invoke(config);
        }

        private void Refresh(string body, string etag, DateTime now)
        {
            if (!WriteCache(body, etag, now))
            {
                Refuse("the cache could not be written");
                return;
            }

            _cacheBody = body;
            _etag = etag;
            _received = now;
            _failures = 0;
            LastProblem = null;
        }

        private void Refuse(string problem)
        {
            _failures++;
            LastProblem = problem;
        }

        private bool WriteCache(string body, string etag, DateTime received)
        {
            return _store.Write(CacheFile, received.Ticks.ToString(CultureInfo.InvariantCulture) + "\n" + (etag ?? "") + "\n" + body);
        }

        private void LoadCache()
        {
            string text = _store.Read(CacheFile);
            string[] parts = text?.Split(new[] { '\n' }, 3);
            if (parts == null || parts.Length < 3 || !long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks))
            {
                return;
            }

            AdsConfig config = AdsConfig.Read(parts[2], _expected, out string problem);
            if (config == null)
            {
                LastProblem = "the cache is refused: " + problem;
                return;
            }

            _cached = config;
            _cacheBody = parts[2];
            _etag = parts[1].Length > 0 ? parts[1] : null;
            _received = new DateTime(ticks, DateTimeKind.Utc);
            Active = config;
        }
    }

    public sealed class FixtureTransport : IConfigTransport
    {
        public FetchResult Served { get; set; } = FetchResult.Failed("the fixture serves nothing yet");

        public int Requests { get; private set; }

        public string LastETag { get; private set; }

        public void Fetch(string etag, Action<FetchResult> done)
        {
            Requests++;
            LastETag = etag;
            done(Served);
        }
    }
}
