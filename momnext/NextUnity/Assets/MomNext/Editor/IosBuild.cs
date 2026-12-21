#if UNITY_IOS
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// The iPhone build: exports the Xcode project of the App Store app "Run from Mom: Flying Slipper"
    /// (bundle id com.techevo.runfromyourmom, the app the earlier web-wrapper build 104 belongs to), with the REAL AdMob iOS
    /// app id and rewarded unit (never Google's test ids) and the StoreKit 2 products com.techevo.runfromyourmom.*.
    /// The Xcode project is archived, signed and uploaded on a Mac by .github/workflows/momnext-ios.yml (after pod install).
    /// Batch: Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget iOS -executeMethod MomNext.EditorTools.IosBuild.BuildXcode
    ///        [-xcodePath Builds/iOS] [-versionName 2.0.0] [-buildNumber 201]
    public static class IosBuild
    {
        public const string BundleId = "com.techevo.runfromyourmom";
        /// Real AdMob app "Run from Mom iOS" (also in ios-runfrommom/project.yml).
        public const string AdMobAppId = "ca-app-pub-4647899953334911~6503200602";
        public const string MinIos = "15.0";   // StoreKit 2
        const string TestPublisher = "ca-app-pub-3940256099942544";

        [MenuItem("MomNext/Build iOS Xcode project (App Store)")]
        public static void BuildXcode()
        {
            if (!File.Exists(HaraSceneBuilder.ScenePath)) HaraSceneBuilder.Build();
            if (Monetize.RewardedUnit.StartsWith(TestPublisher) || AdMobAppId.StartsWith(TestPublisher))
                throw new Exception("MomNext iOS: test AdMob ids in a store build");
            foreach (var unit in new[] { Monetize.InterstitialUnit, Monetize.BannerUnit, Monetize.AppOpenUnit, Monetize.RewardedInterUnit, Monetize.NativeUnit })
                if (unit.StartsWith(TestPublisher)) throw new Exception("MomNext iOS: test AdMob ids in a store build");
            var ios = NamedBuildTarget.iOS;
            PlayerSettings.SetApplicationIdentifier(ios, BundleId);
            PlayerSettings.productName = "Run from Mom";
            PlayerSettings.companyName = "TechEvo";
            PlayerSettings.bundleVersion = Arg("-versionName") ?? "2.0.0";
            PlayerSettings.iOS.buildNumber = Arg("-buildNumber") ?? "200";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = MinIos;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;  // the live 1.0 is universal (it has iPad screenshots): an update must keep iPad
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;           // signed on the Mac with an App Store profile
            EditorUserBuildSettings.development = false;

            string outPath = Arg("-xcodePath") ?? "Builds/iOS";
            Directory.CreateDirectory(Path.GetFullPath(outPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { HaraSceneBuilder.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[MomNext] iOS Xcode project {s.result} size {s.totalSize} bytes errors {s.totalErrors} -> {outPath} (version {PlayerSettings.bundleVersion} build {PlayerSettings.iOS.buildNumber})");
            if (s.result != BuildResult.Succeeded) throw new Exception("MomNext iOS build failed: " + s.result);
        }

        static string RepoIosApp => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "ios-runfrommom", "RunFromMom"));

        /// Info.plist keys, the app icon, the privacy manifest, the Arabic/English names and the native plugin's settings.
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            // ---- Info.plist ----
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;
            root.SetString("GADApplicationIdentifier", AdMobAppId);
            root.SetString("NSUserTrackingUsageDescription", "This lets us show you more relevant ads and keep Run from Mom free.");
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetString("CFBundleDevelopmentRegion", "en");
            root.SetString("CFBundleDisplayName", "Run from Mom");
            root.SetString("CFBundleIconName", "AppIcon");   // App Store wants it with an asset-catalog icon
            root.SetBoolean("UIRequiresFullScreen", true);   // portrait only, also on iPad (no split view)
            var langs = root.CreateArray("CFBundleLocalizations");
            langs.AddString("en"); langs.AddString("ar");
            // the live 1.0 build had no required capabilities: Unity's list (arm64, metal) would drop devices the old version
            // supported, and App Store Connect refuses such an update (409). Every iOS 15 iPhone has arm64 and Metal anyway.
            if (root.values.ContainsKey("UIRequiredDeviceCapabilities")) root.values.Remove("UIRequiredDeviceCapabilities");
            var nets = root.CreateArray("SKAdNetworkItems");
            foreach (var id in SkAdNetworks()) nets.AddDict().SetString("SKAdNetworkIdentifier", id);
            plist.WriteToFile(plistPath);

            // ---- Xcode project ----
            var projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            string main = proj.GetUnityMainTargetGuid(), fw = proj.GetUnityFrameworkTargetGuid();

            // the plugin: Swift (StoreKit 2) + Objective-C (Google Mobile Ads from CocoaPods) inside UnityFramework
            proj.SetBuildProperty(fw, "SWIFT_VERSION", "5.0");
            proj.SetBuildProperty(fw, "CLANG_ENABLE_MODULES", "YES");
            proj.SetBuildProperty(fw, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "NO");
            proj.AddBuildProperty(fw, "OTHER_LDFLAGS", "-ObjC");
            foreach (var key in new[] { "OTHER_LDFLAGS", "HEADER_SEARCH_PATHS", "FRAMEWORK_SEARCH_PATHS", "LIBRARY_SEARCH_PATHS", "GCC_PREPROCESSOR_DEFINITIONS", "OTHER_CFLAGS", "OTHER_SWIFT_FLAGS" })
            {
                proj.AddBuildProperty(fw, key, "$(inherited)");   // keep what the CocoaPods xcconfig adds
                proj.AddBuildProperty(main, key, "$(inherited)");
            }
            proj.SetBuildProperty(main, "IPHONEOS_DEPLOYMENT_TARGET", MinIos);
            proj.SetBuildProperty(fw, "IPHONEOS_DEPLOYMENT_TARGET", MinIos);
            proj.SetBuildProperty(main, "TARGETED_DEVICE_FAMILY", "1,2");
            proj.AddFrameworkToProject(fw, "StoreKit.framework", false);
            proj.AddFrameworkToProject(fw, "AppTrackingTransparency.framework", false);

            // privacy manifest of the app (the earlier iPhone app's), unless Unity already put one in the app
            var src = RepoIosApp;
            if (proj.FindFileGuidByProjectPath("PrivacyInfo.xcprivacy") == null && File.Exists(Path.Combine(src, "PrivacyInfo.xcprivacy")))
            {
                File.Copy(Path.Combine(src, "PrivacyInfo.xcprivacy"), Path.Combine(path, "PrivacyInfo.xcprivacy"), true);
                proj.AddFileToBuild(main, proj.AddFile("PrivacyInfo.xcprivacy", "PrivacyInfo.xcprivacy", PBXSourceTree.Source));
            }

            // the home-screen name and the tracking prompt in English and Arabic
            WriteStrings(path, proj, main, "en", "Run from Mom", "This lets us show you more relevant ads and keep Run from Mom free.");
            WriteStrings(path, proj, main, "ar", "اهرب من أمك", "يساعدنا هذا على عرض إعلانات أنسب لك وإبقاء اللعبة مجانية.");
            proj.WriteToFile(projPath);

            // ---- app icon: the live app's 1024 px icon as the single-size icon Xcode makes every size from ----
            var icon = Path.Combine(src, "Assets.xcassets", "AppIcon.appiconset");
            var dst = FindAppIconSet(path);
            if (dst != null && Directory.Exists(icon))
            {
                foreach (var f in Directory.GetFiles(dst)) File.Delete(f);
                foreach (var f in Directory.GetFiles(icon)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
                Debug.Log("[MomNext] iOS app icon copied into " + dst);
            }
            else Debug.LogWarning("[MomNext] iOS app icon not copied (set " + (dst ?? "none") + ", source " + icon + ")");

            // ---- Podfile for the Mac job (pod install, then build the .xcworkspace) ----
            File.WriteAllText(Path.Combine(path, "Podfile"),
                "source 'https://cdn.cocoapods.org/'\n" +
                "platform :ios, '" + MinIos + "'\n" +
                "install! 'cocoapods', :warn_for_unused_master_specs_repo => false\n" +
                "target 'UnityFramework' do\n" +
                "  pod 'Google-Mobile-Ads-SDK', '11.13.0'\n" +
                "  pod 'GoogleUserMessagingPlatform', '~> 2.7'\n" +
                "end\n" +
                "target 'Unity-iPhone' do\n" +
                "end\n" +
                "post_install do |installer|\n" +
                "  installer.pods_project.targets.each do |t|\n" +
                "    t.build_configurations.each { |c| c.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '" + MinIos + "' }\n" +
                "  end\n" +
                "end\n");
            Debug.Log("[MomNext] iOS post-process done: Info.plist keys, plugin settings, privacy manifest, en/ar names, Podfile");
        }

        static void WriteStrings(string path, PBXProject proj, string main, string lang, string name, string tracking)
        {
            var dir = Path.Combine(path, lang + ".lproj");
            if (proj.FindFileGuidByProjectPath(lang + ".lproj") != null || Directory.Exists(dir)) { Debug.Log("[MomNext] " + lang + ".lproj already there, left as is"); return; }
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "InfoPlist.strings"),
                "\"CFBundleDisplayName\" = \"" + name + "\";\n\"NSUserTrackingUsageDescription\" = \"" + tracking + "\";\n", new System.Text.UTF8Encoding(false));
            proj.AddFileToBuild(main, proj.AddFolderReference(lang + ".lproj", lang + ".lproj", PBXSourceTree.Source));
        }

        static string FindAppIconSet(string path)
        {
            var guess = Path.Combine(path, "Unity-iPhone", "Images.xcassets", "AppIcon.appiconset");
            if (Directory.Exists(guess)) return guess;
            foreach (var d in Directory.GetDirectories(path, "AppIcon.appiconset", SearchOption.AllDirectories)) return d;
            return null;
        }

        /// The SKAdNetwork ids of the earlier iPhone app's Info.plist (ios-runfrommom/RunFromMom/Info.plist), Google's at least.
        static string[] SkAdNetworks()
        {
            var ids = new System.Collections.Generic.List<string>();
            var f = Path.Combine(RepoIosApp, "Info.plist");
            if (File.Exists(f))
            {
                var doc = new PlistDocument(); doc.ReadFromFile(f);
                var arr = doc.root["SKAdNetworkItems"];
                if (arr != null)
                    foreach (var e in arr.AsArray().values)
                    {
                        var v = e.AsDict()["SKAdNetworkIdentifier"];
                        if (v != null && !ids.Contains(v.AsString())) ids.Add(v.AsString());
                    }
            }
            if (!ids.Contains("cstr6suwn9.skadnetwork")) ids.Add("cstr6suwn9.skadnetwork");   // Google
            return ids.ToArray();
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
#endif
