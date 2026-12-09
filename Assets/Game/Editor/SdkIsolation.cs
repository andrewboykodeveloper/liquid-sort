using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LiquidSort.Editor
{
    public sealed class SdkIsolation : IPreprocessBuildWithReport, IFilterBuildAssemblies, IPostGenerateGradleAndroidProject,
        IPostprocessBuildWithReport
    {
        public enum Kind
        {
            Other,
            Standard,
            Capture,
            AdDemo,
        }

        public enum Sdk
        {
            AppMetricaPlugin,
            YandexAds,
        }

        private const string KindOfThisBuild = "LiquidSort.Editor.SdkIsolation.KindOfThisBuild";

        private const string AdDemoMark = "LiquidSort.Editor.SdkIsolation.AdDemo";

        private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

        private const string ToolsNamespace = "http://schemas.android.com/tools";

        public const string AutomaticInitialization = "com.yandex.mobile.ads.AUTOMATIC_SDK_INITIALIZATION";

        private const string StashFolder = "Library/AnalyticsIsolation";

        private const string LibraryRecord = "unityLibrary.txt";

        private const string KeptFiles = "files";

        private const string StartupHead = "{\"root\":[";

        private const string StartupEntry = "\\{[^{}]*\\}";

        private const string AssemblyName = "\"assemblyName\":\"(?<name>[^\"]*)\"";

        public int callbackOrder => 1000;

        public static bool AdDemo
        {
            get => SessionState.GetBool(AdDemoMark, false);
            set => SessionState.SetBool(AdDemoMark, value);
        }

        public static Kind KindOf(BuildTarget target, BuildOptions options, bool adDemo)
        {
            if (target != BuildTarget.Android)
            {
                return Kind.Other;
            }

            if ((options & BuildOptions.Development) == 0)
            {
                return Kind.Standard;
            }

            return adDemo ? Kind.AdDemo : Kind.Capture;
        }

        public static Sdk[] LeftOut(Kind kind)
        {
            switch (kind)
            {
                case Kind.Standard:
                    return new[] { Sdk.AppMetricaPlugin, Sdk.YandexAds };
                case Kind.AdDemo:
                    return new[] { Sdk.AppMetricaPlugin };
                default:
                    return new[] { Sdk.YandexAds };
            }
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            PutBack(StashFolder);
            Kind kind = KindOf(report.summary.platform, report.summary.options, AdDemo);
            SessionState.SetInt(KindOfThisBuild, (int)kind);
            Debug.Log("SdkIsolation: this build is " + kind + " and goes out without " + string.Join(" and ", LeftOut(kind)));
        }

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            return Kept(assemblies, LeftOut(KindOf(EditorUserBuildSettings.activeBuildTarget, buildOptions, AdDemo)));
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var kind = (Kind)SessionState.GetInt(KindOfThisBuild, (int)Kind.Other);
            if (kind != Kind.Other)
            {
                Strip(path, StashFolder, kind);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            PutBack(StashFolder);
            SessionState.EraseInt(KindOfThisBuild);
        }

        public static string[] Kept(string[] assemblies, Sdk[] leftOut)
        {
            return assemblies.Where(a => !Dropped(Path.GetFileNameWithoutExtension(a), leftOut)).ToArray();
        }

        public static void Strip(string unityLibrary, string stash, Kind kind)
        {
            Sdk[] leftOut = LeftOut(kind);
            string gradle = Required(Path.Combine(unityLibrary, "build.gradle"));
            string manifest = Required(Path.Combine(unityLibrary, "src", "main", "AndroidManifest.xml"));
            string startup = Required(Path.Combine(unityLibrary, "src", "main", "assets", "bin", "Data", "RuntimeInitializeOnLoads.json"));
            string startupWithout = WithoutStartupEntries(File.ReadAllText(startup), leftOut);
            Directory.CreateDirectory(stash);
            File.WriteAllText(Path.Combine(stash, LibraryRecord), Path.GetFullPath(unityLibrary));

            Keep(unityLibrary, gradle, stash);
            File.WriteAllText(gradle, WithoutDependencies(File.ReadAllText(gradle), leftOut));

            foreach (Sdk sdk in leftOut)
            {
                foreach (string folder in JavaFoldersOf(sdk))
                {
                    string java = Path.Combine(unityLibrary, "src", "main", "java", folder);
                    if (Directory.Exists(java))
                    {
                        foreach (string file in Directory.GetFiles(java, "*", SearchOption.AllDirectories))
                        {
                            Keep(unityLibrary, file, stash);
                        }

                        Directory.Delete(java, true);
                    }
                }

                foreach (string library in LibrariesOf(sdk))
                {
                    string file = Path.Combine(unityLibrary, "libs", library);
                    if (File.Exists(file))
                    {
                        Keep(unityLibrary, file, stash);
                        File.Delete(file);
                    }
                }
            }

            Keep(unityLibrary, manifest, stash);
            EditManifest(manifest, leftOut.SelectMany(MetaDataPrefixesOf).ToArray(), kind == Kind.AdDemo);

            Keep(unityLibrary, startup, stash);
            File.WriteAllText(startup, startupWithout);
        }

        public static void PutBack(string stash)
        {
            if (!Directory.Exists(stash))
            {
                return;
            }

            string record = Path.Combine(stash, LibraryRecord);
            string files = Path.GetFullPath(Path.Combine(stash, KeptFiles));
            int count = 0;
            if (File.Exists(record) && Directory.Exists(files))
            {
                string unityLibrary = File.ReadAllText(record);
                foreach (string kept in Directory.GetFiles(files, "*", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(unityLibrary, kept.Substring(files.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(kept, target, true);
                    File.SetLastWriteTimeUtc(target, File.GetLastWriteTimeUtc(kept));
                    count++;
                }
            }

            Directory.Delete(stash, true);
            Debug.Log($"SdkIsolation: {count} files of the Gradle project are back as Unity wrote them");
        }

        public static void EditManifest(string manifest, string[] dropPrefixes, bool adDemo)
        {
            var document = new XmlDocument { PreserveWhitespace = true };
            document.Load(manifest);
            var names = new XmlNamespaceManager(document.NameTable);
            names.AddNamespace("android", AndroidNamespace);
            XmlNode application = document.SelectSingleNode("/manifest/application");
            if (application == null)
            {
                throw new BuildFailedException("SdkIsolation: the Gradle project's manifest has no application");
            }

            var found = application.SelectNodes("meta-data", names).Cast<XmlElement>()
                .Where(m => dropPrefixes.Any(p => m.GetAttribute("name", AndroidNamespace).StartsWith(p, StringComparison.Ordinal)))
                .ToList();
            foreach (XmlElement item in found)
            {
                application.RemoveChild(item);
            }

            if (adDemo)
            {
                XmlElement root = document.DocumentElement;
                if (!root.HasAttribute("xmlns:tools"))
                {
                    XmlAttribute declaration = document.CreateAttribute("xmlns", "tools", "http://www.w3.org/2000/xmlns/");
                    declaration.Value = ToolsNamespace;
                    root.Attributes.Append(declaration);
                }

                XmlElement meta = document.CreateElement("meta-data");
                meta.Attributes.Append(Attribute(document, "android", "name", AndroidNamespace, AutomaticInitialization));
                meta.Attributes.Append(Attribute(document, "android", "value", AndroidNamespace, "false"));
                meta.Attributes.Append(Attribute(document, "tools", "replace", ToolsNamespace, "android:value"));
                application.AppendChild(meta);
            }

            if (found.Count == 0 && !adDemo)
            {
                return;
            }

            using (var writer = XmlWriter.Create(manifest, new XmlWriterSettings { Encoding = new UTF8Encoding(false) }))
            {
                document.Save(writer);
            }
        }

        public static string WithoutDependencies(string text, Sdk[] leftOut)
        {
            Sdk[] kept = ((Sdk[])Enum.GetValues(typeof(Sdk))).Except(leftOut).ToArray();
            string[] lines = text.Split('\n');
            string[] needed = lines.Where(l => kept.Any(s => l.Contains(DependencyFileOf(s)))).Select(Artifact).Where(a => a != null).ToArray();
            return string.Join("\n", lines.Where(line =>
                !leftOut.Any(s => MarksOf(s).Any(line.Contains))
                || kept.Any(s => line.Contains(DependencyFileOf(s)))
                || (!line.TrimStart().StartsWith("//", StringComparison.Ordinal) && needed.Contains(Artifact(line)))));
        }

        private static string Artifact(string line)
        {
            Match m = Regex.Match(line, "'(?<group>[^':]+):(?<name>[^':]+):[^']*'");
            return m.Success ? m.Groups["group"].Value + ":" + m.Groups["name"].Value : null;
        }

        public static string WithoutStartupEntries(string json, Sdk[] leftOut)
        {
            int end = json.LastIndexOf("]}", StringComparison.Ordinal);
            string[] entries = json.StartsWith(StartupHead, StringComparison.Ordinal) && end >= StartupHead.Length
                ? Regex.Matches(json.Substring(StartupHead.Length, end - StartupHead.Length), StartupEntry).Cast<Match>().Select(m => m.Value).ToArray()
                : null;
            if (entries == null || StartupHead + string.Join(",", entries) + json.Substring(end) != json)
            {
                throw new BuildFailedException("SdkIsolation: Unity's startup list is not in the shape {\"root\":[{…},{…}]} this step reads");
            }

            return StartupHead + string.Join(",", entries.Where(e => !Dropped(Regex.Match(e, AssemblyName).Groups["name"].Value, leftOut)))
                + json.Substring(end);
        }

        private static bool Dropped(string assembly, Sdk[] leftOut)
        {
            return leftOut.Any(s => AssembliesOf(s).Contains(assembly));
        }

        private static string[] AssembliesOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin
                ? new[] { "AppMetrica", "Game.Analytics" }
                : new[] { "YandexMobileAds", "AppMetricaAdRevenueAdapter", "Game.Ads", "Game.Ads.Yandex" };
        }

        private static string DependencyFileOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin ? "io.appmetrica.analytics/Editor/AppMetricaDependencies.xml" : "YandexMobileAds/Editor/YandexMobileadsDependencies.xml";
        }

        private static string[] MarksOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin
                ? new[] { DependencyFileOf(sdk), "'io.appmetrica.analytics:" }
                : new[] { DependencyFileOf(sdk), "'com.yandex.android:", "yandex-ads-unity-plugin" };
        }

        private static string[] JavaFoldersOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin
                ? new[] { Path.Combine("io", "appmetrica", "analytics") }
                : new[] { Path.Combine("io", "appmetrica", "adrevenueadapter") };
        }

        private static string[] LibrariesOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin ? new string[0] : new[] { "yandex-ads-unity-plugin.aar" };
        }

        private static string[] MetaDataPrefixesOf(Sdk sdk)
        {
            return sdk == Sdk.AppMetricaPlugin ? new[] { "io.appmetrica.analytics." } : new string[0];
        }

        private static XmlAttribute Attribute(XmlDocument document, string prefix, string name, string space, string value)
        {
            XmlAttribute attribute = document.CreateAttribute(prefix, name, space);
            attribute.Value = value;
            return attribute;
        }

        private static string Required(string path)
        {
            if (!File.Exists(path))
            {
                throw new BuildFailedException("SdkIsolation: the Gradle project has no " + path);
            }

            return path;
        }

        private static void Keep(string unityLibrary, string file, string stash)
        {
            string library = Path.GetFullPath(unityLibrary).TrimEnd('/', '\\');
            string kept = Path.Combine(stash, KeptFiles, Path.GetFullPath(file).Substring(library.Length + 1));
            if (File.Exists(kept))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(kept));
            File.Copy(file, kept);
            File.SetLastWriteTimeUtc(kept, File.GetLastWriteTimeUtc(file));
        }
    }
}
