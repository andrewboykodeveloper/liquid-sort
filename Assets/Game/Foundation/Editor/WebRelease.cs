using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LiquidSort.Foundation.Editor
{
    public static class WebRelease
    {
        private const string Folder = "Builds/Web";

        public static void Build()
        {
            var code = 1;
            var projectArgs = PlayerSettings.GetAdditionalIl2CppArgs();
            try
            {
                if (Directory.Exists(Folder))
                {
                    Directory.Delete(Folder, true);
                }

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0)
                {
                    throw new InvalidOperationException("the build settings list no enabled scene");
                }

                var prefixMap = "--compiler-flags=-ffile-prefix-map=\"" + EditorApplication.applicationContentsPath + "\"=/unity";
                PlayerSettings.SetAdditionalIl2CppArgs((projectArgs + " " + prefixMap).Trim());
                var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Folder,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                }).summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("the web build ended " + summary.result + " with " + summary.totalErrors + " errors");
                }

                KeepSaves(Path.Combine(Folder, "index.html"));
                Debug.Log("WebRelease: built " + Folder + ", " + summary.totalSize / 1048576 + " MB in " + summary.totalTime.TotalSeconds.ToString("F0") + " s");
                code = 0;
            }
            catch (Exception e)
            {
                Debug.LogError("WebRelease: " + e.Message);
            }
            finally
            {
                PlayerSettings.SetAdditionalIl2CppArgs(projectArgs);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        private static void KeepSaves(string page)
        {
            var html = File.ReadAllText(page);
            if (Regex.IsMatch(html, @"^[ \t]*config\.autoSyncPersistentDataPath\s*=\s*true;", RegexOptions.Multiline))
            {
                return;
            }

            var turned = Regex.Replace(html, @"^(?<indent>[ \t]*)//\s*config\.autoSyncPersistentDataPath\s*=\s*true;", "${indent}config.autoSyncPersistentDataPath = true;", RegexOptions.Multiline);
            if (turned == html)
            {
                throw new InvalidOperationException("the page has no autoSyncPersistentDataPath line to turn on: Unity's web template changed");
            }

            File.WriteAllText(page, turned);
        }
    }
}
