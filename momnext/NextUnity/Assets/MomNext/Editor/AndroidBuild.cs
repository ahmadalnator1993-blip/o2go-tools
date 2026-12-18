using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Debug APK with its own application ID, so the installed original game and its saves are untouched.
    /// Batch:  Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget Android -executeMethod MomNext.EditorTools.AndroidBuild.BuildDebugApk -apkPath Builds/Android/MomNext-Codex.apk
    public static class AndroidBuild
    {
        public const string AppId = "com.techevo.runfrommom.next.codex";

        [MenuItem("MomNext/Build Debug APK")]
        public static void BuildDebugApk()
        {
            bool bundle=Arg("-aabPath")!=null;
            if(bundle&&Arg("-rewardQA")=="1")throw new InvalidOperationException("Cannot bundle simulated ads");
            HaraSceneBuilder.Build();
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AppId);
            PlayerSettings.productName = "Run From Your Mom V3";
            PlayerSettings.companyName = "TechEvo";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64; // x86_64 too so the debug APK runs on the test emulator (ARM translation crashed with SIGILL)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.useCustomKeystore = false;     // debug signing only, never production keys
            EditorUserBuildSettings.buildAppBundle = bundle;
            EditorUserBuildSettings.development = false;

            string outPath = Arg("-aabPath") ?? Arg("-apkPath") ?? Arg("-customBuildPath") ?? "Builds/Android/MomNext-Codex.apk";
            if(bundle&&!outPath.EndsWith(".aab"))throw new ArgumentException("Expected .aab");
            if (!bundle&&!outPath.EndsWith(".apk")) outPath = Path.Combine(outPath, "MomNext-Codex.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { HaraSceneBuilder.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                extraScriptingDefines = Arg("-rewardQA")=="1" ? new[] {"MOM_REWARD_QA"} : new string[0],
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[MomNext] build {s.result} size {s.totalSize} bytes time {s.totalTime} errors {s.totalErrors} -> {outPath}");
            if (s.result != BuildResult.Succeeded) throw new Exception("MomNext Android build failed: " + s.result);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
