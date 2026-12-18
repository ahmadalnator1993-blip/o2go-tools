using System;
using System.IO;
using UnityEngine;

namespace MomNext
{
    /// Share (idea 39): a picture of the screen as a PNG in the cache folder, sent to Android's share sheet through the
    /// FileProvider that Editor/ShareAndroid.cs adds to the build (authority: the app id + ".momshare"). When the picture
    /// can't be shared, the text with the distance and the challenge code is shared instead; in the editor and on other
    /// platforms the text goes to the clipboard. Nothing is uploaded: the phone's own share sheet does the rest.
    public static class ShareKit
    {
        public const string AuthoritySuffix = ".momshare", FileName = "momnext_share.png";

        /// Call right after WaitForEndOfFrame. True when a share sheet opened (or the text was copied).
        public static bool ShareScreen(string text, string title)
        {
            string path = null;
            Texture2D shot = null;
            try
            {
                shot = ScreenCapture.CaptureScreenshotAsTexture();
                var png = shot.EncodeToPNG();
                path = Path.Combine(Application.temporaryCachePath, FileName);
                File.WriteAllBytes(path, png);
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] share: no picture (" + e.Message + ")"); path = null; }
            finally { if (shot) UnityEngine.Object.Destroy(shot); }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (path != null && AndroidShare(path, text, title)) return true;
            return AndroidShare(null, text, title);
#else
            return AlbumKit.Copy(text);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// ACTION_SEND with the picture as a content URI (read permission granted to the chosen app), or text only.
        static bool AndroidShare(string path, string text, string title)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                    if (path != null)
                    {
                        using (var file = new AndroidJavaObject("java.io.File", path))
                        using (var provider = new AndroidJavaClass("androidx.core.content.FileProvider"))
                        using (var uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", activity, Application.identifier + AuthoritySuffix, file))
                        using (var clipClass = new AndroidJavaClass("android.content.ClipData"))
                        using (var clip = clipClass.CallStatic<AndroidJavaObject>("newRawUri", "", uri))
                        {
                            intent.Call<AndroidJavaObject>("setType", "image/png");
                            intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                            intent.Call("setClipData", clip);
                            intent.Call<AndroidJavaObject>("addFlags", 1);   // FLAG_GRANT_READ_URI_PERMISSION
                        }
                    }
                    else intent.Call<AndroidJavaObject>("setType", "text/plain");
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, title))
                    {
                        if (path != null) chooser.Call<AndroidJavaObject>("addFlags", 1);
                        activity.Call("startActivity", chooser);
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MomNext] share" + (path != null ? " picture" : " text") + " failed: " + e.Message);
                return false;
            }
        }
#endif
    }
}
