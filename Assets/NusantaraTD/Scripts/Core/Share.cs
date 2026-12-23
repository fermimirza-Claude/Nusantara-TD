using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Membagikan gambar lewat lembar berbagi Android (WhatsApp, TikTok, dll.). Gambar disimpan ke Pictures/NusantaraTD
    /// melalui MediaStore, jadi tidak perlu izin penyimpanan. Di Android 8-9 (tanpa penyimpanan bertaut) hanya teks yang dibagikan.
    /// </summary>
    public static class Share
    {
        /// <summary>True bila lembar berbagi berhasil dibuka.</summary>
        public static bool Image(byte[] png, string fileName, string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    AndroidJavaObject uri = version.GetStatic<int>("SDK_INT") >= 29 ? Store(activity, png, fileName) : null;
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                    if (uri != null)
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png").Dispose();
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri).Dispose();
                        intent.Call<AndroidJavaObject>("addFlags", 1).Dispose();   // FLAG_GRANT_READ_URI_PERMISSION
                    }
                    else intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Nusantara TD"))
                        activity.Call("startActivity", chooser);
                    uri?.Dispose();
                }
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("Berbagi gagal: " + e.GetType().Name); return false; }
#else
            GUIUtility.systemCopyBuffer = text;
            return false;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject Store(AndroidJavaObject activity, byte[] png, string fileName)
        {
            using (var values = new AndroidJavaObject("android.content.ContentValues"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (var target = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            {
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/NusantaraTD");
                var uri = resolver.Call<AndroidJavaObject>("insert", target, values);
                if (uri == null) return null;
                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    stream.Call("write", (sbyte[])(System.Array)png);
                    stream.Call("close");
                }
                return uri;
            }
        }
#endif
    }
}
