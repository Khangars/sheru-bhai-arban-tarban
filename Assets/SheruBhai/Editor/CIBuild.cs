using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>
    /// GitHub Actions (GameCI) isko call karta hai: setup karo, phir Android APK banao.
    /// Local PC pe Unity ki zaroorat nahi.
    /// </summary>
    public static class CIBuild
    {
        public static void BuildAndroid()
        {
            Setup.Prepare();

            string path = GetArg("-customBuildPath") ?? "build/Android/SheruBhai.apk";
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Setup.ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                // UnityLinker kabhi kabhi crash (segfault) karta hai. Stripping band karke ek baar aur try karo.
                Debug.LogWarning("[SheruBhai] Pehla build fail, ab Minimal stripping aur bina engine stripping ke dobara try.");
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
                PlayerSettings.stripEngineCode = false;
                report = BuildPipeline.BuildPlayer(options);
            }
            ulong bytes = report.summary.totalSize;
            Debug.Log($"[SheruBhai] Build result: {report.summary.result}, size: {bytes / (1024f * 1024f):0.0} MB, path: {path}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("[SheruBhai] Android build fail hua, upar ke errors dekho.");
        }

        static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
