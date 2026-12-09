using UnityEngine;

namespace LiquidSort.Unity
{
    public sealed class AnalyticsSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/Game/Data/AnalyticsSettings.asset";

        [SerializeField] private string _testKey = "";

        public string TestKey => string.IsNullOrWhiteSpace(_testKey) ? null : _testKey.Trim();
    }
}
