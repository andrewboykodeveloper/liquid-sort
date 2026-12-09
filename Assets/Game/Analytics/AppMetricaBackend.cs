using System.Collections.Generic;
using LiquidSort.Core;
using LiquidSort.Unity;
using Io.AppMetrica;
using UnityEngine;

namespace Game.Analytics
{
    public sealed class AppMetricaBackend : IAnalyticsBackend
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register()
        {
            AnalyticsBackends.Native = () => new AppMetricaBackend();
        }
#endif

        public string Name => "AppMetrica Unity 6.10.0";

        public void Activate(string key, TelemetryBuild build)
        {
            AppMetrica.Activate(new AppMetricaConfig(key)
            {
                AdvIdentifiersTracking = false,
                LocationTracking = false,
                RevenueAutoTrackingEnabled = false,
                AppOpenTrackingEnabled = false,
                Logs = false,
                CrashReporting = true,
                SessionsAutoTrackingEnabled = true,
                DataSendingEnabled = true,
            });
        }

        public void SetSending(bool on)
        {
            AppMetrica.SetDataSendingEnabled(on);
        }

        public void Report(string name, IReadOnlyDictionary<string, string> fields)
        {
            AppMetrica.ReportEvent(name, EventJson.Write(fields));
        }
    }
}
