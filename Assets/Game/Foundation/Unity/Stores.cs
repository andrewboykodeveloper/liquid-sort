using System;
using LiquidSort.Foundation.Ports;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LiquidSort.Foundation.Unity
{
    [NoAutoStaticsCleanup]
    public static class Stores
    {
        private static Func<IStore> _registered;

        public static bool PlayTest => _registered != null;

        public static IStore Open()
        {
            return _registered != null ? _registered() : new NoStore("this build carries no store");
        }

        public static void Register(Func<IStore> create)
        {
            _registered = create ?? throw new ArgumentNullException(nameof(create));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            _registered = null;
        }
    }
}
