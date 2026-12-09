using System.Collections.Generic;
using System.Globalization;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core
{
    public sealed class TelemetryBuild
    {
        public const string LocalConfig = "local";

        public TelemetryBuild(string appVersion, string buildNumber, string platform, string channel)
        {
            AppVersion = appVersion ?? "";
            BuildNumber = buildNumber ?? "";
            Platform = platform ?? "";
            Channel = channel ?? "";
        }

        public string AppVersion { get; }

        public string BuildNumber { get; }

        public string Platform { get; }

        public string Channel { get; }
    }

    public sealed class PlayTelemetry : IPathFacts
    {
        private readonly IAnalytics _sink;
        private readonly PrivacyService _privacy;
        private readonly TelemetryBuild _build;
        private readonly Dictionary<string, Attempt> _open = new Dictionary<string, Attempt>();
        private int _attempts;

        public PlayTelemetry(IAnalytics sink, PrivacyService privacy, TelemetryBuild build)
        {
            _sink = sink;
            _privacy = privacy;
            _build = build;
        }

        public void LessonStarted(string lesson, string attempt)
        {
            Attempt started = Begin(lesson);
            started.Told = Track("tutorial_start", started, false, ("lesson_id", lesson), ("lesson_attempt", attempt));
        }

        public void LessonCompleted(string lesson, string attempt, int moves)
        {
            Attempt ended = End(lesson);
            Track("tutorial_complete", ended, true, ("lesson_id", lesson), ("lesson_attempt", attempt), ("outcome", "win"), ("moves", Number(moves)),
                ("hints", Number(ended.Hints)));
        }

        public void HintShown(string where, int brew)
        {
            _open.TryGetValue(KeyOf(where, brew), out Attempt attempt);
            if (attempt != null)
            {
                attempt.Hints++;
            }

            if (brew < 0)
            {
                Track("hint_delivered", attempt, false, ("lesson_id", where));
            }
            else
            {
                Track("hint_delivered", attempt, false, ("order_id", where), ("brew_index", Number(brew)));
            }
        }

        public void MixesOpened(string where, int brew, bool required)
        {
            _open.TryGetValue(KeyOf(where, brew), out Attempt attempt);
            string kind = required ? "required" : "voluntary";
            if (brew < 0)
            {
                Track("mix_recipe_open", attempt, false, ("lesson_id", where), ("kind", kind));
            }
            else
            {
                Track("mix_recipe_open", attempt, false, ("order_id", where), ("brew_index", Number(brew)), ("kind", kind));
            }
        }

        public void OrderAccepted(string order, int number)
        {
            Track("order_start", null, false, ("order_id", order), ("order_number", Number(number)));
        }

        public void BrewStarted(string order, int brew)
        {
            Attempt started = Begin(KeyOf(order, brew));
            started.Told = Track("level_start", started, false, ("order_id", order), ("brew_index", Number(brew)));
        }

        public void BrewWon(string order, int brew, int moves, int hints, int stars)
        {
            Attempt ended = End(KeyOf(order, brew));
            Track("level_end", ended, true, ("order_id", order), ("brew_index", Number(brew)), ("outcome", "win"), ("moves", Number(moves)),
                ("hints", Number(hints)), ("stars", Number(stars)));
        }

        public void BrewRestarted(string order, int brew, int moves, int hints)
        {
            Attempt ended = End(KeyOf(order, brew));
            Track("level_end", ended, true, ("order_id", order), ("brew_index", Number(brew)), ("outcome", "restart"), ("moves", Number(moves)),
                ("hints", Number(hints)));
            BrewStarted(order, brew);
        }

        public void RitualStarted(string order)
        {
            Track("ritual_start", null, false, ("order_id", order));
        }

        public void OrderSealed(string order, int stars, int totalStars)
        {
            Track("order_complete", null, false, ("order_id", order), ("stars", Number(stars)), ("stars_total", Number(totalStars)));
        }

        public void SaveRecovered(string save, LessonLoad outcome)
        {
            if (outcome != LessonLoad.Backup && outcome != LessonLoad.Broken)
            {
                return;
            }

            Track("save_recovery", null, false, ("save", save), ("outcome", outcome == LessonLoad.Backup ? "backup" : "refused"));
        }

        private static string KeyOf(string where, int brew)
        {
            return brew < 0 ? where : where + "#" + Number(brew);
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private Attempt Begin(string key)
        {
            var attempt = new Attempt(NextId());
            _open[key] = attempt;
            return attempt;
        }

        private Attempt End(string key)
        {
            if (_open.TryGetValue(key, out Attempt attempt))
            {
                _open.Remove(key);
                return attempt;
            }

            return new Attempt(NextId());
        }

        private string NextId()
        {
            _attempts++;
            return Number(_attempts);
        }

        private bool Track(string name, Attempt attempt, bool end, params (string Key, string Value)[] fields)
        {
            if (_sink == null || !_privacy.Allowed)
            {
                return false;
            }

            var properties = new Dictionary<string, string>
            {
                ["app_version"] = _build.AppVersion,
                ["build_number"] = _build.BuildNumber,
                ["platform"] = _build.Platform,
                ["release_channel"] = _build.Channel,
                ["config_revision"] = TelemetryBuild.LocalConfig,
            };
            foreach ((string key, string value) in fields)
            {
                properties[key] = value;
            }

            if (attempt != null)
            {
                properties["attempt_id"] = attempt.Id;
                if (end)
                {
                    properties["resumed"] = attempt.Told ? "false" : "true";
                }
            }

            _sink.Track(name, properties);
            return true;
        }

        private sealed class Attempt
        {
            public Attempt(string id)
            {
                Id = id;
            }

            public string Id { get; }

            public bool Told { get; set; }

            public int Hints { get; set; }
        }
    }
}
