using UnityEngine;

namespace LiquidSort.Foundation.Unity
{
    public sealed class DeviceOverride : MonoBehaviour
    {
        public static bool Requested => false;

        public static bool DeviceRequested => false;

        public ScriptedInput Bot { get; } = new ScriptedInput();

        public ScreenProfile Profile => null;

        public int Seed => 0;
    }
}
