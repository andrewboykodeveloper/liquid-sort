using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LiquidSort.Unity
{
    [NoAutoStaticsCleanup]
    public static class AnalyticsBackends
    {
        public static Func<IAnalyticsBackend> Native { get; set; }

        public static string Key { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Native = null;
            Key = null;
        }
    }
}
