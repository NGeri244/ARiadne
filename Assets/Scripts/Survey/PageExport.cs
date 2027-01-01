using System;
using UnityEngine;

// Saves the printable page to the phone and opens the share menu, from where it can be printed or sent.
public static class PageExport
{
    const string Mime = "application/pdf";

    public static bool TryShare(byte[] pdf, string fileName, out string place)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        place = "Download/ARiadne";
        try
        {
            ShareOnAndroid(pdf, fileName, place);
            return true;
        }
        catch (AndroidJavaException exception)
        {
            Debug.LogException(exception);
            return false;
        }
#else
        place = System.IO.Path.Combine(Application.persistentDataPath, fileName);
        System.IO.File.WriteAllBytes(place, pdf);
        return true;
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void ShareOnAndroid(byte[] pdf, string fileName, string folder)
    {
        const int GrantRead = 1;

        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
        using (var values = new AndroidJavaObject("android.content.ContentValues"))
        using (var downloads = new AndroidJavaClass("android.provider.MediaStore$Downloads"))
        using (var collection = downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
        {
            values.Call("put", "_display_name", fileName);
            values.Call("put", "mime_type", Mime);
            values.Call("put", "relative_path", folder);

            using (var file = resolver.Call<AndroidJavaObject>("insert", collection, values))
            {
                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", file))
                {
                    var bytes = new sbyte[pdf.Length];
                    Buffer.BlockCopy(pdf, 0, bytes, 0, pdf.Length);
                    stream.Call("write", bytes);
                    stream.Call("close");
                }

                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                using (var intents = new AndroidJavaClass("android.content.Intent"))
                {
                    intent.Call<AndroidJavaObject>("setType", Mime).Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", file).Dispose();
                    intent.Call<AndroidJavaObject>("addFlags", GrantRead).Dispose();
                    using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, "Print or send the code"))
                        activity.Call("startActivity", chooser);
                }
            }
        }
    }
#endif
}
