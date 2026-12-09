using System;
using System.Collections.Generic;
using LiquidSort.Core;
using LiquidSort.Foundation.Ports;
using UnityEngine;

namespace LiquidSort.Unity
{
    public sealed class AnalyticsService : IAnalytics, IDisposable
    {
        private readonly IAnalyticsBackend _backend;
        private readonly string _key;
        private readonly TelemetryBuild _build;

        public AnalyticsService(IAnalyticsBackend backend, PrivacyService privacy, string key, TelemetryBuild build)
        {
            _backend = backend;
            Privacy = privacy;
            _key = key;
            _build = build;
            Privacy.PrivacyChanged += OnPrivacyChanged;
            Apply(Privacy.Choice);
        }

        public PrivacyService Privacy { get; }

        public bool Available => _backend != null;

        public bool Started { get; private set; }

        public bool AskedThisRun { get; set; }

        public void Track(string eventName, IReadOnlyDictionary<string, string> properties = null)
        {
            if (Started && Privacy.Allowed)
            {
                _backend.Report(eventName, properties ?? new Dictionary<string, string>());
            }
        }

        public void Dispose()
        {
            Privacy.PrivacyChanged -= OnPrivacyChanged;
        }

        private void OnPrivacyChanged(PrivacyChanged changed)
        {
            Apply(changed.Choice);
        }

        private void Apply(PrivacyChoice choice)
        {
            if (_backend == null)
            {
                return;
            }

            if (choice != PrivacyChoice.Allow)
            {
                if (Started)
                {
                    _backend.SetSending(false);
                    Debug.Log("Analytics: sending off");
                }

                return;
            }

            if (Started)
            {
                _backend.SetSending(true);
                Debug.Log("Analytics: sending on");
                return;
            }

            if (string.IsNullOrEmpty(_key))
            {
                Debug.Log("Analytics: allowed, and this build has no test key, so " + _backend.Name + " does not start");
                return;
            }

            _backend.Activate(_key, _build);
            Started = true;
            Debug.Log("Analytics: " + _backend.Name + " started");
        }
    }
}
