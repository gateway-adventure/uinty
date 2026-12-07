#if UNITY_ANDROID
using UnityEngine;

public static class AndroidClipboard
{
    private static AndroidJavaObject clipboardManager;
    private static AndroidJavaObject currentActivity;

    static AndroidClipboard()
    {
        using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        }

        using (var contextClass = new AndroidJavaClass("android.content.Context"))
        {
            string clipboardService = contextClass.GetStatic<string>("CLIPBOARD_SERVICE");
            clipboardManager = currentActivity.Call<AndroidJavaObject>("getSystemService", clipboardService);
        }
    }

    public static void CopyToClipboard(string text)
    {
        using (var clipDataClass = new AndroidJavaClass("android.content.ClipData"))
        {
            using (var clipData = clipDataClass.CallStatic<AndroidJavaObject>("newPlainText", "text", text))
            {
                clipboardManager.Call("setPrimaryClip", clipData);
            }
        }
    }

    public static string PasteFromClipboard()
    {
        if (!clipboardManager.Call<bool>("hasPrimaryClip"))
            return string.Empty;

        using (var clipData = clipboardManager.Call<AndroidJavaObject>("getPrimaryClip"))
        {
            if (clipData != null)
            {
                using (var item = clipData.Call<AndroidJavaObject>("getItemAt", 0))
                {
                    if (item != null)
                    {
                        var text = item.Call<string>("getText");
                        return text ?? string.Empty;
                    }
                }
            }
        }

        return string.Empty;
    }
}
#endif
