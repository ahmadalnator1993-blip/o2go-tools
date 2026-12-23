using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Google Play now asks for targetSdk 36. Unity 6000.0's Android Gradle plugin predates API 36 and refuses a compileSdk it
    /// was not tested with unless gradle.properties says otherwise, so this adds android.suppressUnsupportedCompileSdk=36
    /// to the generated Gradle project. Nothing else changes; a problem is logged and the build goes on.
    public sealed class GradleSdkAndroid : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 30;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            try
            {
                var root = Directory.GetParent(path).FullName;   // path is unityLibrary
                var props = Path.Combine(root, "gradle.properties");
                var text = File.Exists(props) ? File.ReadAllText(props) : "";
                if (!text.Contains("android.suppressUnsupportedCompileSdk"))
                    File.AppendAllText(props, "\nandroid.suppressUnsupportedCompileSdk=36\n");
                Debug.Log("[MomNext] gradle.properties: android.suppressUnsupportedCompileSdk=36");
            }
            catch (System.Exception e) { Debug.LogWarning("[MomNext] gradle.properties not changed: " + e.Message); }
        }
    }
}
