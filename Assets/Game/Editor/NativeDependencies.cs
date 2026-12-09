using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LiquidSort.Editor
{
    public static class NativeDependencies
    {
        public static void ResolveAndroid()
        {
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
                    && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    throw new InvalidOperationException("the copy could not switch to Android");
                }

                var resolver = Type.GetType("GooglePlayServices.PlayServicesResolver, Google.JarResolver", false)
                    ?? throw new InvalidOperationException("EDM's Android resolver is not loaded");
                var resolve = resolver.GetMethod("ResolveSync", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(bool) }, null)
                    ?? throw new InvalidOperationException("EDM has no ResolveSync(bool)");
                var resolved = (bool)resolve.Invoke(null, new object[] { true });
                Debug.Log("NativeDependencies: Android resolution " + (resolved ? "succeeded" : "failed"));
                EditorApplication.Exit(resolved ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogError("NativeDependencies: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
