using System;
using LiquidSort.Core;
using LiquidSort.Foundation.Ports;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LiquidSort.Unity
{
    [NoAutoStaticsCleanup]
    public static class AppStart
    {
        public static bool Levels { get; set; }

        public static bool PathAlone { get; set; }

        public static string SaveRoot { get; set; }

        public static string Profile { get; set; }

        public static string Language { get; set; }

        public static Vector2? Viewport { get; set; }

        public static bool ShortMotion { get; set; }

        public static bool SpellBot { get; set; }

        public static int RitualHold { get; set; } = -1;

        public static string Showcase { get; set; }

        public static Func<ISaveStorage, ISaveStorage> LessonSave { get; set; }

        public static Func<GameRules, ISaveStorage> CaptureSave { get; set; }

        public static Action<GameObject> Service { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Levels = false;
            PathAlone = false;
            SaveRoot = null;
            Profile = null;
            Language = null;
            Viewport = null;
            ShortMotion = false;
            SpellBot = false;
            RitualHold = -1;
            Showcase = null;
            LessonSave = null;
            CaptureSave = null;
            Service = null;
        }
    }
}
