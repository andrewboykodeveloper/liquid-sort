using System;
using System.IO;
using System.Linq;
using LiquidSort.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using Kind = LiquidSort.Editor.SdkIsolation.Kind;
using Sdk = LiquidSort.Editor.SdkIsolation.Sdk;

namespace LiquidSort.Tests.Editor
{
    public sealed class SdkIsolationTest
    {
        private const string Template =
            "dependencies {\n" +
            "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
            "// Android Resolver Dependencies Start\n" +
            "    implementation 'androidx.annotation:annotation:1.7.1' // Packages/io.appmetrica.analytics/Editor/AppMetricaDependencies.xml:5\n" +
            "    implementation 'androidx.lifecycle:lifecycle-process:2.4.1' // Assets/YandexMobileAds/Editor/YandexMobileadsDependencies.xml:12\n" +
            "    implementation 'com.yandex.android:mobileads:8.6.0' // Assets/YandexMobileAds/Editor/YandexMobileadsDependencies.xml:7\n" +
            "    // implementation 'io.appmetrica.analytics:analytics:8.0.0' // Assets/YandexMobileAds/Editor/YandexMobileadsDependencies.xml:17\n" +
            "    implementation 'io.appmetrica.analytics:analytics:8.4.1' // Packages/io.appmetrica.analytics/Editor/AppMetricaDependencies.xml:4\n" +
            "// Android Resolver Dependencies End\n" +
            "    implementation(name: 'yandex-ads-unity-plugin', ext:'aar')\n" +
            "}\n";

        private const string FileTree = "    implementation fileTree(dir: 'libs', include: ['*.jar'])";

        private const string Annotation = "'androidx.annotation:annotation:1.7.1'";

        private const string Lifecycle = "'androidx.lifecycle:lifecycle-process:2.4.1'";

        private const string MobileAds = "'com.yandex.android:mobileads:8.6.0'";

        private const string YandexAppMetrica = "'io.appmetrica.analytics:analytics:8.0.0'";

        private const string AppMetrica = "'io.appmetrica.analytics:analytics:8.4.1'";

        private const string PluginLibrary = "name: 'yandex-ads-unity-plugin'";

        private const string Manifest =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" package=\"com.unity3d.player\">\n" +
            "  <application>\n" +
            "    <meta-data android:name=\"unity.splash-mode\" android:value=\"0\" />\n" +
            "    <meta-data android:name=\"io.appmetrica.analytics.plugin_id\" android:value=\"unity-6.10.0\" />\n" +
            "    <meta-data android:name=\"io.appmetrica.analytics.plugin_supported_ad_revenue_sources\" android:value=\"\" />\n" +
            "  </application>\n" +
            "</manifest>\n";

        private const string CrashHandler =
            "{\"assemblyName\":\"AppMetrica\",\"nameSpace\":\"Io.AppMetrica.Internal\",\"className\":\"CrashHandler\",\"methodName\":\"Init\",\"loadTypes\":1,\"isUnityClass\":false}";

        private const string Register =
            "{\"assemblyName\":\"Game.Analytics\",\"nameSpace\":\"Game.Analytics\",\"className\":\"AppMetricaBackend\",\"methodName\":\"Register\",\"loadTypes\":2,\"isUnityClass\":false}";

        private const string AdsRegister =
            "{\"assemblyName\":\"Game.Ads.Yandex\",\"nameSpace\":\"Game.Ads.Yandex\",\"className\":\"YandexRewarded\",\"methodName\":\"Register\",\"loadTypes\":2,\"isUnityClass\":false}";

        private const string AppStart =
            "{\"assemblyName\":\"LiquidSort.Unity\",\"nameSpace\":\"LiquidSort.Unity\",\"className\":\"AppStart\",\"methodName\":\"Clear\",\"loadTypes\":4,\"isUnityClass\":false}";

        private const string Backends =
            "{\"assemblyName\":\"LiquidSort.Unity\",\"nameSpace\":\"LiquidSort.Unity\",\"className\":\"AnalyticsBackends\",\"methodName\":\"Clear\",\"loadTypes\":4,\"isUnityClass\":false}";

        private const string Burst =
            "{\"assemblyName\":\"Unity.Collections\",\"nameSpace\":\"\",\"className\":\"$BurstDirectCallInitializer\",\"methodName\":\"Initialize\",\"loadTypes\":2,\"isUnityClass\":true}";

        private const string Startup = "{\"root\":[" + CrashHandler + "," + Register + "," + AdsRegister + "," + AppStart + "," + Backends + "," + Burst + "]}\r\n";

        private static readonly string[] Assemblies =
        {
            "AppMetrica.dll", "Game.Analytics.dll", "YandexMobileAds.dll", "AppMetricaAdRevenueAdapter.dll", "Game.Ads.dll", "Game.Ads.Yandex.dll",
            "LiquidSort.Unity.dll", "LiquidSort.Core.dll",
        };

        [Test]
        public void EachBuildIsOfItsKind()
        {
            Assert.That(SdkIsolation.KindOf(BuildTarget.Android, BuildOptions.None, false), Is.EqualTo(Kind.Standard));
            Assert.That(SdkIsolation.KindOf(BuildTarget.Android, BuildOptions.Development, false), Is.EqualTo(Kind.Capture));
            Assert.That(SdkIsolation.KindOf(BuildTarget.Android, BuildOptions.Development, true), Is.EqualTo(Kind.AdDemo));
            Assert.That(SdkIsolation.KindOf(BuildTarget.Android, BuildOptions.None, true), Is.EqualTo(Kind.Standard), "the demo is a development build");
            Assert.That(SdkIsolation.KindOf(BuildTarget.iOS, BuildOptions.Development, false), Is.EqualTo(Kind.Other));
            Assert.That(SdkIsolation.KindOf(BuildTarget.WebGL, BuildOptions.None, false), Is.EqualTo(Kind.Other));
            Assert.That(SdkIsolation.KindOf(BuildTarget.StandaloneWindows64, BuildOptions.Development, false), Is.EqualTo(Kind.Other));
        }

        [Test]
        public void EachKindLeavesOutItsSdks()
        {
            Assert.That(SdkIsolation.LeftOut(Kind.Standard), Is.EquivalentTo(new[] { Sdk.AppMetricaPlugin, Sdk.YandexAds }));
            Assert.That(SdkIsolation.LeftOut(Kind.Capture), Is.EquivalentTo(new[] { Sdk.YandexAds }));
            Assert.That(SdkIsolation.LeftOut(Kind.AdDemo), Is.EquivalentTo(new[] { Sdk.AppMetricaPlugin }));
            Assert.That(SdkIsolation.LeftOut(Kind.Other), Is.EquivalentTo(new[] { Sdk.YandexAds }), "ads only in the demo");
        }

        [Test]
        public void EachKindKeepsItsAssemblies()
        {
            Assert.That(SdkIsolation.Kept(Assemblies, SdkIsolation.LeftOut(Kind.Standard)), Is.EqualTo(new[] { "LiquidSort.Unity.dll", "LiquidSort.Core.dll" }));
            Assert.That(SdkIsolation.Kept(Assemblies, SdkIsolation.LeftOut(Kind.Capture)),
                Is.EqualTo(new[] { "AppMetrica.dll", "Game.Analytics.dll", "LiquidSort.Unity.dll", "LiquidSort.Core.dll" }));
            Assert.That(SdkIsolation.Kept(Assemblies, SdkIsolation.LeftOut(Kind.AdDemo)),
                Is.EqualTo(new[] { "YandexMobileAds.dll", "AppMetricaAdRevenueAdapter.dll", "Game.Ads.dll", "Game.Ads.Yandex.dll", "LiquidSort.Unity.dll", "LiquidSort.Core.dll" }));
        }

        [Test]
        public void EachKindKeepsItsDependencies()
        {
            string standard = SdkIsolation.WithoutDependencies(Template, SdkIsolation.LeftOut(Kind.Standard));
            Assert.That(standard, Does.Contain(FileTree));
            Assert.That(standard, Does.Contain("// Android Resolver Dependencies End"));
            Assert.That(new[] { Annotation, Lifecycle, MobileAds, YandexAppMetrica, AppMetrica, PluginLibrary }.Where(standard.Contains), Is.Empty);

            string capture = SdkIsolation.WithoutDependencies(Template, SdkIsolation.LeftOut(Kind.Capture));
            Assert.That(capture, Does.Contain(Annotation).And.Contain(AppMetrica).And.Contain(FileTree), "the capture as it was");
            Assert.That(new[] { Lifecycle, MobileAds, YandexAppMetrica, PluginLibrary }.Where(capture.Contains), Is.Empty);

            string demo = SdkIsolation.WithoutDependencies(Template, SdkIsolation.LeftOut(Kind.AdDemo));
            Assert.That(demo, Does.Contain(Lifecycle).And.Contain(MobileAds).And.Contain(PluginLibrary).And.Contain(FileTree));
            Assert.That(demo, Does.Contain(AppMetrica), "Yandex asks for AppMetrica's library, and the resolver met it with this line");
            Assert.That(demo, Does.Not.Contain(Annotation), "what only the game's AppMetrica plugin asks for goes");
            Assert.That(demo, Does.Contain("// implementation " + YandexAppMetrica), "the resolver's comment stays as it is");
        }

        [Test]
        public void AResolverLineOfTwoFilesStaysWhileOneOfThemStays()
        {
            string both = "    implementation 'io.appmetrica.analytics:analytics:8.4.1' // Packages/io.appmetrica.analytics/Editor/AppMetricaDependencies.xml:4, " +
                "Assets/YandexMobileAds/Editor/YandexMobileadsDependencies.xml:17\n";
            Assert.That(SdkIsolation.WithoutDependencies(both, SdkIsolation.LeftOut(Kind.Capture)), Is.EqualTo(both));
            Assert.That(SdkIsolation.WithoutDependencies(both, SdkIsolation.LeftOut(Kind.AdDemo)), Is.EqualTo(both));
            Assert.That(SdkIsolation.WithoutDependencies(both, SdkIsolation.LeftOut(Kind.Standard)), Is.EqualTo("\n").Or.Empty);
        }

        [Test]
        public void EachKindKeepsItsStartupEntries()
        {
            string Expected(params string[] entries) => "{\"root\":[" + string.Join(",", entries) + "]}\r\n";
            Assert.That(SdkIsolation.WithoutStartupEntries(Startup, SdkIsolation.LeftOut(Kind.Standard)), Is.EqualTo(Expected(AppStart, Backends, Burst)));
            Assert.That(SdkIsolation.WithoutStartupEntries(Startup, SdkIsolation.LeftOut(Kind.Capture)),
                Is.EqualTo(Expected(CrashHandler, Register, AppStart, Backends, Burst)));
            Assert.That(SdkIsolation.WithoutStartupEntries(Startup, SdkIsolation.LeftOut(Kind.AdDemo)),
                Is.EqualTo(Expected(AdsRegister, AppStart, Backends, Burst)));
            Assert.That(SdkIsolation.WithoutStartupEntries("{\"root\":[]}", SdkIsolation.LeftOut(Kind.Standard)), Is.EqualTo("{\"root\":[]}"));
        }

        [Test]
        public void AStartupListOfAnotherShapeStopsTheBuild()
        {
            Sdk[] all = SdkIsolation.LeftOut(Kind.Standard);
            Assert.Throws<BuildFailedException>(() => SdkIsolation.WithoutStartupEntries("{\"root\": [" + CrashHandler + "]}", all), "spaces");
            Assert.Throws<BuildFailedException>(() => SdkIsolation.WithoutStartupEntries("{\"root\":[" + CrashHandler + ", " + AppStart + "]}", all), "spaces");
            Assert.Throws<BuildFailedException>(() => SdkIsolation.WithoutStartupEntries("{\"methods\":[" + CrashHandler + "]}", all), "another name");
            Assert.Throws<BuildFailedException>(() => SdkIsolation.WithoutStartupEntries("{\"root\":[{\"assemblyName\":\"AppMetrica\",\"of\":{}}]}", all), "nested");
            Assert.Throws<BuildFailedException>(() => SdkIsolation.WithoutStartupEntries("", all), "empty");
        }

        [Test]
        public void TheStandardBuildsGradleProjectLosesBothSdksAndGetsThemBack()
        {
            WithProject("standard", (library, stash, paths) =>
            {
                SdkIsolation.Strip(library, stash, Kind.Standard);

                string gradle = File.ReadAllText(paths.Gradle);
                Assert.That(gradle, Does.Not.Contain("appmetrica").And.Not.Contain("yandex"));
                Assert.That(gradle, Does.Contain(FileTree));
                Assert.That(File.Exists(paths.Proxy), Is.False);
                Assert.That(File.Exists(paths.RevenueProxy), Is.False);
                Assert.That(File.Exists(paths.Unity), Is.True);
                Assert.That(File.Exists(paths.PluginAar), Is.False);
                string manifest = File.ReadAllText(paths.Manifest);
                Assert.That(manifest, Does.Not.Contain("appmetrica").And.Not.Contain(SdkIsolation.AutomaticInitialization));
                Assert.That(manifest, Does.Contain("android:name=\"unity.splash-mode\""));
                Assert.That(manifest, Does.StartWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>"));
                Assert.That(File.ReadAllText(paths.Startup), Is.EqualTo("{\"root\":[" + AppStart + "," + Backends + "," + Burst + "]}\r\n"));
            });
        }

        [Test]
        public void TheCapturesGradleProjectLosesOnlyTheAds()
        {
            WithProject("capture", (library, stash, paths) =>
            {
                SdkIsolation.Strip(library, stash, Kind.Capture);

                string gradle = File.ReadAllText(paths.Gradle);
                Assert.That(gradle, Does.Contain(AppMetrica).And.Contain(Annotation).And.Not.Contain("yandex"));
                Assert.That(File.Exists(paths.Proxy), Is.True, "the game's AppMetrica plugin stays whole");
                Assert.That(File.Exists(paths.RevenueProxy), Is.False, "the ad revenue adapter's Java is Yandex's package's");
                Assert.That(File.Exists(paths.PluginAar), Is.False);
                Assert.That(File.ReadAllText(paths.Manifest), Does.Contain("io.appmetrica.analytics.plugin_id").And.Not.Contain(SdkIsolation.AutomaticInitialization));
                Assert.That(File.ReadAllText(paths.Startup), Does.Contain(CrashHandler).And.Contain(Register).And.Not.Contain(AdsRegister));
            });
        }

        [Test]
        public void TheAdDemosGradleProjectKeepsTheAdsWithTheirStartLeftToTheGame()
        {
            WithProject("addemo", (library, stash, paths) =>
            {
                SdkIsolation.Strip(library, stash, Kind.AdDemo);

                string gradle = File.ReadAllText(paths.Gradle);
                Assert.That(gradle, Does.Contain(MobileAds).And.Contain(Lifecycle).And.Contain(PluginLibrary).And.Contain(AppMetrica));
                Assert.That(gradle, Does.Not.Contain(Annotation));
                Assert.That(File.Exists(paths.Proxy), Is.False, "no AppMetrica plugin of the game's");
                Assert.That(File.Exists(paths.RevenueProxy), Is.True, "Yandex's package as it comes");
                Assert.That(File.Exists(paths.PluginAar), Is.True);
                string manifest = File.ReadAllText(paths.Manifest);
                Assert.That(manifest, Does.Not.Contain("io.appmetrica.analytics."));
                Assert.That(manifest, Does.Contain("xmlns:tools=\"http://schemas.android.com/tools\""));
                Assert.That(manifest, Does.Contain("<meta-data android:name=\"" + SdkIsolation.AutomaticInitialization +
                    "\" android:value=\"false\" tools:replace=\"android:value\" />"));
                Assert.That(File.ReadAllText(paths.Startup), Does.Contain(AdsRegister).And.Not.Contain(CrashHandler).And.Not.Contain(Register));
            });
        }

        [Test]
        public void AProjectWithoutItsStartupListStopsTheBuild()
        {
            string root = Path.Combine(Path.GetTempPath(), "sdk-isolation-missing");
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }

            string library = Path.Combine(root, "unityLibrary");
            string stash = Path.Combine(root, "stash");
            Write(Path.Combine(library, "build.gradle"), Template);
            Write(Path.Combine(library, "src", "main", "AndroidManifest.xml"), Manifest);
            try
            {
                Assert.Throws<BuildFailedException>(() => SdkIsolation.Strip(library, stash, Kind.Standard));
                Assert.That(File.ReadAllText(Path.Combine(library, "build.gradle")), Is.EqualTo(Template), "nothing changes");
                Assert.That(Directory.Exists(stash), Is.False);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private sealed class Paths
        {
            public string Gradle;
            public string Manifest;
            public string Startup;
            public string Proxy;
            public string RevenueProxy;
            public string Unity;
            public string PluginAar;
        }

        private static void WithProject(string name, Action<string, string, Paths> check)
        {
            string root = Path.Combine(Path.GetTempPath(), "sdk-isolation-" + name);
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }

            string library = Path.Combine(root, "unityLibrary");
            string stash = Path.Combine(root, "stash");
            var paths = new Paths
            {
                Gradle = Path.Combine(library, "build.gradle"),
                Manifest = Path.Combine(library, "src", "main", "AndroidManifest.xml"),
                Startup = Path.Combine(library, "src", "main", "assets", "bin", "Data", "RuntimeInitializeOnLoads.json"),
                Proxy = Path.Combine(library, "src", "main", "java", "io", "appmetrica", "analytics", "plugin", "unity", "AppMetricaProxy.java"),
                RevenueProxy = Path.Combine(library, "src", "main", "java", "io", "appmetrica", "adrevenueadapter", "plugin", "unity", "AdRevenueAdapterProxy.java"),
                Unity = Path.Combine(library, "src", "main", "java", "com", "unity3d", "player", "Kept.java"),
                PluginAar = Path.Combine(library, "libs", "yandex-ads-unity-plugin.aar"),
            };
            Write(paths.Proxy, "package io.appmetrica.analytics.plugin.unity;");
            Write(paths.RevenueProxy, "package io.appmetrica.adrevenueadapter.plugin.unity;");
            Write(paths.Unity, "package com.unity3d.player;");
            Write(paths.PluginAar, "an aar");
            Write(paths.Gradle, Template);
            Write(paths.Manifest, Manifest);
            Write(paths.Startup, Startup);
            string[] asUnityWroteIt = Files(library);
            try
            {
                check(library, stash, paths);

                SdkIsolation.PutBack(stash);
                Assert.That(Files(library), Is.EqualTo(asUnityWroteIt), "the next build, of another kind, finds the project as Unity wrote it");
                Assert.That(Directory.Exists(stash), Is.False);
                Assert.DoesNotThrow(() => SdkIsolation.PutBack(stash), "nothing is left to put back");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 11, 7, 12, 14, 13, DateTimeKind.Utc));
        }

        private static string[] Files(string folder)
        {
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => f.Substring(folder.Length) + " " + File.GetLastWriteTimeUtc(f).Ticks + " " + File.ReadAllText(f)).ToArray();
        }
    }
}
