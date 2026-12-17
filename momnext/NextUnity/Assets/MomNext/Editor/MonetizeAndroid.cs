using System;
using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Adds what the ads/billing plugin (Assets/Plugins/Android/MomMonetize.java) needs to the Gradle project Unity writes,
    /// right after Unity generates it and before Gradle runs:
    ///  - unityLibrary/build.gradle: the AdMob, UMP consent and Play Billing libraries (same versions as the shipped app)
    ///  - unityLibrary/src/main/AndroidManifest.xml: the AdMob app id meta-data (the ads SDK stops the app at launch without it)
    ///  - gradle.properties: android.useAndroidX=true
    ///  - unityLibrary/proguard-unity.txt: keeps the plugin class, which C# reaches only by name
    /// Done here instead of a custom mainTemplate.gradle so it never depends on the exact template text of this Unity
    /// version or on the "Custom Main Gradle Template" switch in Player Settings (this repo doesn't commit ProjectSettings).
    /// The dependencies and the app id are written together, so a build either has both or neither.
    public sealed class MonetizeAndroid : IPostGenerateGradleAndroidProject
    {
        public const string AdsLib = "com.google.android.gms:play-services-ads:23.6.0";
        public const string UmpLib = "com.google.android.ump:user-messaging-platform:3.1.0";
        public const string BillingLib = "com.android.billingclient:billing:8.0.0";

        /// Google's public test app id (safe: shows "Test Ad", never paid, can't get the account in trouble).
        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        /// The real "Run From Your Mom" AdMob app id (public already in android/runfrommom/app/build.gradle). Release AAB only.
        public const string RealAppId = "ca-app-pub-4647899953334911~2584242099";

        const string Marker = "// MomNext monetize (added by MonetizeAndroid.cs)";

        public int callbackOrder => 10;

        /// True only while AndroidBuild.BuildReleaseAab runs, or when MOM_REAL_ADS is in the Android scripting defines.
        public static bool RealAds =>
            AndroidBuild.RealAdsBuild || PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Contains("MOM_REAL_ADS");

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string appId = RealAds ? RealAppId : TestAppId;
            AddDependencies(Path.Combine(path, "build.gradle"));
            AddAppId(Path.Combine(path, "src", "main", "AndroidManifest.xml"), appId);
            AddProperty(Path.Combine(path, "..", "gradle.properties"), "android.useAndroidX", "true");
            AddKeepRule(Path.Combine(path, "proguard-unity.txt"));
            Debug.Log("[MomNext] monetize: Gradle project patched at " + path + " (AdMob app id " + (RealAds ? "REAL" : "Google test") + ")");
        }

        static void AddDependencies(string gradle)
        {
            if (!File.Exists(gradle)) throw new BuildFailedException("[MomNext] monetize: no build.gradle at " + gradle);
            var text = File.ReadAllText(gradle);
            if (text.Contains(Marker)) return;
            var sb = new StringBuilder(text);
            if (!text.EndsWith("\n")) sb.Append('\n');
            sb.Append('\n').Append(Marker).Append('\n')
              .Append("dependencies {\n")
              .Append("    implementation '").Append(AdsLib).Append("'\n")
              .Append("    implementation '").Append(UmpLib).Append("'\n")
              .Append("    implementation '").Append(BillingLib).Append("'\n")
              .Append("}\n");
            File.WriteAllText(gradle, sb.ToString());
        }

        static void AddAppId(string manifest, string appId)
        {
            if (!File.Exists(manifest)) throw new BuildFailedException("[MomNext] monetize: no AndroidManifest.xml at " + manifest);
            const string Ns = "http://schemas.android.com/apk/res/android";
            const string Key = "com.google.android.gms.ads.APPLICATION_ID";
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.Load(manifest);
            var root = doc.DocumentElement;
            if (root == null) throw new BuildFailedException("[MomNext] monetize: empty manifest " + manifest);
            var app = root.SelectSingleNode("application") as XmlElement;
            if (app == null) { app = doc.CreateElement("application"); root.AppendChild(app); }
            XmlElement meta = null;
            foreach (XmlNode n in app.ChildNodes)
                if (n is XmlElement e && e.Name == "meta-data" && e.GetAttribute("name", Ns) == Key) { meta = e; break; }
            if (meta == null)
            {
                meta = doc.CreateElement("meta-data");
                var name = doc.CreateAttribute("android", "name", Ns); name.Value = Key; meta.Attributes.Append(name);
                app.AppendChild(meta);
            }
            var val = meta.GetAttributeNode("value", Ns);
            if (val == null) { val = doc.CreateAttribute("android", "value", Ns); meta.Attributes.Append(val); }
            val.Value = appId;
            doc.Save(manifest);
        }

        static void AddProperty(string file, string key, string value)
        {
            string text = File.Exists(file) ? File.ReadAllText(file) : "";
            foreach (var line in text.Split('\n'))
                if (line.Trim().StartsWith(key + "=", StringComparison.Ordinal)) return;   // Unity already set it: leave Unity's value
            File.WriteAllText(file, text + (text.Length == 0 || text.EndsWith("\n") ? "" : "\n") + key + "=" + value + "\n");
        }

        static void AddKeepRule(string file)
        {
            if (!File.Exists(file)) return;   // no consumer ProGuard file: nothing is minified against it either
            var text = File.ReadAllText(file);
            if (text.Contains("com.techevo.momnext")) return;
            File.WriteAllText(file, text + (text.EndsWith("\n") ? "" : "\n") + "-keep class com.techevo.momnext.** { *; }\n");
        }
    }
}
