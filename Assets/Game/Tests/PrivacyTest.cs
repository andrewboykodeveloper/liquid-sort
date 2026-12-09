using System.Collections;
using System.Collections.Generic;
using System.IO;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public class PrivacyTest
    {
        private sealed class TestBackend : IAnalyticsBackend
        {
            public readonly List<string> Calls = new List<string>();

            public string Name => "the test's backend";

            public void Activate(string key, TelemetryBuild build) => Calls.Add("start " + key);

            public void SetSending(bool on) => Calls.Add(on ? "sending on" : "sending off");

            public void Report(string name, IReadOnlyDictionary<string, string> fields) => Calls.Add("event " + name);
        }

        private static string Saves => Path.Combine(Application.temporaryCachePath, "privacy-test");

        [TearDown]
        public void NoBackend()
        {
            AnalyticsBackends.Native = null;
            AnalyticsBackends.Key = null;
        }

        [UnityTest]
        public IEnumerator TheChoiceIsAskedKeptApartFromTheSavesAndChangedInTheSettings()
        {
            var backend = new TestBackend();
            AnalyticsBackends.Native = () => backend;
            AnalyticsBackends.Key = "test-key";
            using (var player = new AppPlayer(Saves))
            {
                string choice = Path.Combine(player.Saves, "privacy", PrivacyService.Key + ".txt");
                yield return player.Open();
                yield return player.Until(() => player.Root.Screens.CurrentDialog == UiNames.PrivacyDialog, "the privacy question");
                Assert.AreEqual(player.Text(TextKeys.PrivacyText), player.Words(UiNames.PrivacyText));
                Assert.AreEqual(player.Text(TextKeys.PrivacyAllow), player.Ui.Q<Button>(UiNames.PrivacyAllow).text);
                Assert.AreEqual(player.Text(TextKeys.PrivacyDeny), player.Ui.Q<Button>(UiNames.PrivacyDeny).text);
                Assert.IsFalse(player.Shown(UiNames.PrivacyState), "the first question says nothing of a choice not made");

                yield return player.Press(UiNames.PrivacyBack);
                Assert.IsNull(player.Root.Screens.CurrentDialog);
                Assert.IsEmpty(backend.Calls, "unknown starts nothing");
                Assert.IsFalse(File.Exists(choice), "no answer, nothing written");

                yield return player.Open();
                yield return player.Until(() => player.Root.Screens.CurrentDialog == UiNames.PrivacyDialog, "the privacy question again");
                yield return player.Press(UiNames.PrivacyAllow);
                Assert.IsNull(player.Root.Screens.CurrentDialog);
                Assert.AreEqual(new[] { "start test-key" }, backend.Calls);
                Assert.AreEqual("allow", File.ReadAllText(choice).Trim());
                Assert.IsFalse(Directory.Exists(player.PathFolder) && Directory.GetFiles(player.PathFolder, "privacy*").Length > 0);

                yield return player.Press(UiNames.HomeSettings);
                yield return player.Until(() => player.Shown(UiNames.SettingsBack), "the settings");
                Assert.IsTrue(player.Shown(UiNames.Privacy));
                yield return player.Press(UiNames.Privacy);
                Assert.AreEqual(UiNames.PrivacyDialog, player.Root.Screens.CurrentDialog);
                Assert.AreEqual(player.Text(TextKeys.PrivacyOn), player.Words(UiNames.PrivacyState));
                yield return player.Press(UiNames.PrivacyDeny);
                Assert.AreEqual(UiNames.SettingsDialog, player.Root.Screens.CurrentDialog);
                Assert.AreEqual("sending off", backend.Calls[backend.Calls.Count - 1]);
                Assert.AreEqual("deny", File.ReadAllText(choice).Trim());

                backend.Calls.Clear();
                yield return player.Open();
                yield return null;
                Assert.AreNotEqual(UiNames.PrivacyDialog, player.Root.Screens.CurrentDialog);
                Assert.IsEmpty(backend.Calls);
            }
        }

        [UnityTest]
        public IEnumerator WithNoSdkNothingIsAskedAndTheSettingsHaveNoPrivacyRow()
        {
            using (var player = new AppPlayer(Saves))
            {
                yield return player.Open();
                yield return null;
                Assert.AreNotEqual(UiNames.PrivacyDialog, player.Root.Screens.CurrentDialog);
                yield return player.Press(UiNames.HomeSettings);
                Assert.AreEqual(UiNames.SettingsDialog, player.Root.Screens.CurrentDialog);
                yield return player.Until(() => player.Shown(UiNames.SettingsBack), "the settings");
                Assert.IsFalse(player.Shown(UiNames.Privacy));
            }
        }
    }
}
