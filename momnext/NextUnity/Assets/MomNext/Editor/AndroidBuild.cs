using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Debug APK with its own application ID, so the installed original game and its saves are untouched.
    /// Batch:  Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget Android -executeMethod MomNext.EditorTools.AndroidBuild.BuildDebugApk -apkPath Builds/Android/MomNext-debug.apk
    public static class AndroidBuild
    {
        public const string AppId = "com.techevo.runfrommom.next.debug";

        [MenuItem("MomNext/Build Debug APK")]
        public static void BuildDebugApk()
        {
            if (!File.Exists(HaraSceneBuilder.ScenePath)) HaraSceneBuilder.Build();
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AppId);
            PlayerSettings.productName = "Run From Your Mom NEXT";
            PlayerSettings.companyName = "TechEvo";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64; // x86_64 too so the debug APK runs on the test emulator (ARM translation crashed with SIGILL)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.useCustomKeystore = false;     // debug signing only, never production keys
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;

            string outPath = Arg("-apkPath") ?? Arg("-customBuildPath") ?? "Builds/Android/MomNext-debug.apk";
            if (!outPath.EndsWith(".apk")) outPath = Path.Combine(outPath, "MomNext-debug.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { HaraSceneBuilder.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[MomNext] build {s.result} size {s.totalSize} bytes time {s.totalTime} errors {s.totalErrors} -> {outPath}");
            if (s.result != BuildResult.Succeeded) throw new Exception("MomNext Android build failed: " + s.result);
        }

        /// True only while BuildReleaseAab runs: MonetizeAndroid then writes the REAL AdMob app id into the manifest.
        public static bool RealAdsBuild { get; private set; }

        /// Play app bundle with the REAL AdMob ids (scripting define MOM_REAL_ADS) and the Play package that owns the
        /// in-app products. NOT signed with any production key: Unity's debug key signs it; the owner re-signs it with the
        /// upload key before uploading. Never run by CI. Nothing is uploaded or published.
        /// Batch: Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget Android -executeMethod MomNext.EditorTools.AndroidBuild.BuildReleaseAab
        ///        [-aabPath Builds/Android/MomNext-release.aab] [-appId com.techevo.runfromyourmom] [-versionCode 1001] [-versionName 2.0.1] [-targetSdk 36]
        [MenuItem("MomNext/Build Release AAB (real ads, unsigned for Play)")]
        public static void BuildReleaseAab()
        {
            if (!File.Exists(HaraSceneBuilder.ScenePath)) HaraSceneBuilder.Build();
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, Arg("-appId") ?? ReleaseAppId);
            PlayerSettings.productName = "Run From Your Mom";
            PlayerSettings.companyName = "TechEvo";
            PlayerSettings.bundleVersion = Arg("-versionName") ?? "2.0.0";
            PlayerSettings.Android.bundleVersionCode = int.TryParse(Arg("-versionCode"), out var vc) ? vc : 1000;   // must be above the live Play build
            if (int.TryParse(Arg("-targetSdk"), out var tsdk)) PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)tsdk;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // x86_64 too: Chromebooks, TVs and x86 tablets the 1.0 web build reached (Play splits by ABI, so phones download no more)
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.useCustomKeystore = false;     // never a production key here; the owner signs the AAB
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;

            string outPath = Arg("-aabPath") ?? "Builds/Android/MomNext-release.aab";
            if (!outPath.EndsWith(".aab")) outPath = Path.Combine(outPath, "MomNext-release.aab");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            RealAdsBuild = true;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { HaraSceneBuilder.ScenePath },
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    extraScriptingDefines = new[] { "MOM_REAL_ADS" },
                    options = BuildOptions.None
                });
                var s = report.summary;
                Debug.Log($"[MomNext] release AAB {s.result} size {s.totalSize} bytes errors {s.totalErrors} -> {outPath} (debug-signed; re-sign with the upload key)");
                if (s.result != BuildResult.Succeeded) throw new Exception("MomNext release AAB failed: " + s.result);
            }
            finally { RealAdsBuild = false; EditorUserBuildSettings.buildAppBundle = false; }
        }

        /// The package the Play products (no_ads, coins_*, season_pass) and the AdMob app belong to.
        public const string ReleaseAppId = "com.techevo.runfromyourmom";

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
