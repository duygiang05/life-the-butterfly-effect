using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Life.Editor
{
    /// <summary>
    /// Android APK build automation supporting both local PowerShell builds and GameCI (GDD Section 16.2 & 17).
    /// Verifies BuildResult.Succeeded and non-empty APK artifact on disk.
    /// </summary>
    public static class BuildAutomation
    {
        [MenuItem("LIFE/9. Build Android Debug APK")]
        public static void BuildAndroid()
        {
            string mode = Environment.GetEnvironmentVariable("LIFE_BUILD_MODE");
            if (string.IsNullOrEmpty(mode)) mode = "Debug";

            string outputPath = Environment.GetEnvironmentVariable("LIFE_BUILD_OUTPUT");
            if (string.IsNullOrEmpty(outputPath))
            {
                outputPath = Path.Combine("Builds", "Android", "LIFE-Android-" + mode.ToLowerInvariant() + ".apk");
            }

            RunAndroidBuild(outputPath, string.Equals(mode, "Debug", StringComparison.OrdinalIgnoreCase));
        }

        public static void BuildAndroidFromGameCI()
        {
            string[] args = Environment.GetCommandLineArgs();
            string customOut = Path.Combine("build", "Android", "LIFE-Android.apk");
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-customBuildPath" && !string.IsNullOrEmpty(args[i + 1]))
                {
                    customOut = args[i + 1];
                    break;
                }
            }
            RunAndroidBuild(customOut, false);
        }

        private static void RunAndroidBuild(string outputPath, bool developmentBuild)
        {
            // Ensure Unity uses embedded Android OpenJDK / SDK / NDK when present
            string androidPlayer = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            if (Directory.Exists(Path.Combine(androidPlayer, "OpenJDK"))) EditorPrefs.SetBool("JdkUseEmbedded", true);
            if (Directory.Exists(Path.Combine(androidPlayer, "SDK"))) EditorPrefs.SetBool("SdkUseEmbedded", true);
            if (Directory.Exists(Path.Combine(androidPlayer, "NDK"))) EditorPrefs.SetBool("NdkUseEmbedded", true);

            // Ensure catalog & project gates pass before building APK
            CatalogValidator.Run();
            ProjectValidator.Run();

            List<string> enabledScenes = new List<string>();
            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
            {
                if (EditorBuildSettings.scenes[i].enabled)
                {
                    enabledScenes.Add(EditorBuildSettings.scenes[i].path);
                }
            }
            if (enabledScenes.Count == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
            }

            string outDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            EditorUserBuildSettings.buildAppBundle = false; // APK for direct preview/testing

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None // Clean player build without Development Build corner watermark
            };

            Debug.Log("[LIFE.BuildAutomation] Building Android APK (" + (developmentBuild ? "Debug" : "Release") + ") -> " + outputPath);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Android build failed: " + summary.result + " (errors=" + summary.totalErrors + ").");
            }

            if (!File.Exists(outputPath))
            {
                throw new FileNotFoundException("Build reported Succeeded but APK file missing at: " + outputPath);
            }
            long size = new FileInfo(outputPath).Length;
            if (size <= 0)
            {
                throw new InvalidOperationException("Built APK is 0 bytes: " + outputPath);
            }

            Debug.Log("[LIFE.BuildAutomation] SUCCEEDED: " + outputPath + " (" + size + " bytes, duration=" + summary.totalTime + ").");
        }
    }
}
