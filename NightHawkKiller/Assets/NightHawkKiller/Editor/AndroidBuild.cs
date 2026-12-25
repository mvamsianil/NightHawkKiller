using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHawkKiller.Editor
{
    /// <summary>Applies the project's Android settings and produces repeatable builds.</summary>
    public static class AndroidBuild
    {
        public const string Version = "4.1.0";
        /// <summary>A working name. The final one is not chosen yet.</summary>
        public const string Product = "Color Pop Ninjas";
        public const string Developer = "Vamsi Anil Modali";
        public const string Contact = "mvamsianil@gmail.com";
        private const int VersionCode = 40100;
        private const string PackageId = "com.colorpopninjas.game";
        private const string DefaultOutput = "Builds/ColorPopNinjas-dev.apk";
        private const int MinApi = 26;
        private const int TargetApi = 36;

        [MenuItem("NightHawkKiller/Apply Android Settings")]
        public static void ApplySettings()
        {
            PlayerSettings.companyName = Developer;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.productName = Product;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ArenaBuilder.AppIcon() }, IconKind.Any);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinApi;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApi;

            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            AssetDatabase.SaveAssets();
        }

        [MenuItem("NightHawkKiller/Build Development APK")]
        public static void BuildDevelopment()
        {
            ApplySettings();

            string output = GetArgument("-buildOutput") ?? DefaultOutput;
            string directory = Path.GetDirectoryName(Path.GetFullPath(output));
            Directory.CreateDirectory(directory);

            EditorUserBuildSettings.buildAppBundle = false;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ArenaBuilder.MazeScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            });

            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"Android build {summary.result} with {summary.totalErrors} error(s).");
            }

            Debug.Log($"[AndroidBuild] Succeeded: {output}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");
        }

        private static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
