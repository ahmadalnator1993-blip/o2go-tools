using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// CI only: a Linux player of the same scene, run under a virtual screen to capture real gameplay frames.
    /// Batch:  Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget StandaloneLinux64 -executeMethod MomNext.EditorTools.LinuxCaptureBuild.Build
    public static class LinuxCaptureBuild
    {
        public static void Build()
        {
            if (!File.Exists(HaraSceneBuilder.ScenePath)) HaraSceneBuilder.Build();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 1170;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
            var outPath = Path.GetFullPath("Builds/Linux/momnext.x86_64");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { HaraSceneBuilder.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[MomNext] linux build {s.result} errors {s.totalErrors} -> {outPath}");
            if (s.result != BuildResult.Succeeded) throw new Exception("MomNext Linux build failed: " + s.result);
        }
    }
}
