using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// The share button (Runtime/ShareKit.cs) hands its screenshot to other apps as a content URI, which Android only allows
    /// through a FileProvider. Right after Unity writes the Gradle project this adds, to unityLibrary:
    ///  - src/main/res/xml/momshare_paths.xml: the app's cache folders (where the PNG is written), nothing else
    ///  - src/main/AndroidManifest.xml: MomShareProvider (androidx.core's FileProvider under its own name, so it never clashes
    ///    with another library's), authority ${applicationId}.momshare, not exported
    ///  - build.gradle: androidx.core (the FileProvider class; the ads library pulls it in as well)
    /// A problem with the provider is logged and the build goes on without it: the share button then shares text only.
    public sealed class ShareAndroid : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 20;   // after MonetizeAndroid (10)
        const string Ns = "http://schemas.android.com/apk/res/android";
        const string Provider = "com.techevo.momnext.MomShareProvider", Paths = "momshare_paths";   // Plugins/Android/MomShareProvider.java

        public const string CoreLib = "androidx.core:core:1.9.0";   // FileProvider; the ads library brings it too, this makes it certain
        const string Marker = "// MomNext share (added by ShareAndroid.cs)";

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // the library first and always: Plugins/Android/MomShareProvider.java is compiled against it
            var gradle = Path.Combine(path, "build.gradle");
            if (File.Exists(gradle))
            {
                var text = File.ReadAllText(gradle);
                if (!text.Contains(Marker))
                    File.WriteAllText(gradle, text + (text.EndsWith("\n") ? "" : "\n") + "\n" + Marker + "\ndependencies {\n    implementation '" + CoreLib + "'\n}\n");
            }
            try
            {
                var xmlDir = Path.Combine(path, "src", "main", "res", "xml");
                Directory.CreateDirectory(xmlDir);
                File.WriteAllText(Path.Combine(xmlDir, Paths + ".xml"),
                    "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                    "<paths xmlns:android=\"http://schemas.android.com/apk/res/android\">\n" +
                    "    <cache-path name=\"momshare_cache\" path=\".\" />\n" +
                    "    <external-cache-path name=\"momshare_ext_cache\" path=\".\" />\n" +
                    "</paths>\n");
                AddProvider(Path.Combine(path, "src", "main", "AndroidManifest.xml"));
                Debug.Log("[MomNext] share: FileProvider added at " + path);
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] share: FileProvider not added (" + e.Message + "); text sharing only"); }
        }

        static void AddProvider(string manifest)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.Load(manifest);
            var root = doc.DocumentElement;
            var app = root?.SelectSingleNode("application") as XmlElement;
            if (app == null) throw new Exception("no <application> in " + manifest);
            foreach (XmlNode n in app.ChildNodes)
                if (n is XmlElement e && e.Name == "provider" && e.GetAttribute("authorities", Ns).EndsWith(".momshare", StringComparison.Ordinal)) return;   // already there
            var p = doc.CreateElement("provider");
            Attr(doc, p, "name", Provider);
            Attr(doc, p, "authorities", "${applicationId}.momshare");
            Attr(doc, p, "exported", "false");
            Attr(doc, p, "grantUriPermissions", "true");
            var meta = doc.CreateElement("meta-data");
            Attr(doc, meta, "name", "android.support.FILE_PROVIDER_PATHS");
            Attr(doc, meta, "resource", "@xml/" + Paths);
            p.AppendChild(meta);
            app.AppendChild(p);
            doc.Save(manifest);
        }

        static void Attr(XmlDocument doc, XmlElement e, string name, string value)
        {
            var a = doc.CreateAttribute("android", name, Ns); a.Value = value; e.Attributes.Append(a);
        }
    }
}
