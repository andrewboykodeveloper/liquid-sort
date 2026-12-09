using System.Collections.Generic;
using LiquidSort.Core;

namespace LiquidSort.Unity
{
    public interface IAnalyticsBackend
    {
        string Name { get; }

        void Activate(string key, TelemetryBuild build);

        void SetSending(bool on);

        void Report(string name, IReadOnlyDictionary<string, string> fields);
    }
}
