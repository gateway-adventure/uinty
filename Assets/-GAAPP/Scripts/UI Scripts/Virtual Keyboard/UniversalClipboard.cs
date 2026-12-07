using UnityEngine;
using System;
using System.Runtime.InteropServices;

public class UniversalClipboard : MonoBehaviour
{
    private static UniversalClipboard instance;
    private static string clipboardCache = "";
    private static Action<string> pasteCallback;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void WebGLCopyToClipboard(string text);

    [DllImport("__Internal")]
    private static extern void WebGLPasteFromClipboard(string gameObjectName, string callbackMethod);
    
    [DllImport("__Internal")]
    private static extern void WebGLRequestClipboardPermission();
#endif

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void _iOSCopyToClipboard(string text);

    [DllImport("__Internal")]
    private static extern string _iOSPasteFromClipboard();

    [DllImport("__Internal")]
    private static extern bool _iOSHasClipboardContent();
#endif

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static void RequestPermission()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLRequestClipboardPermission();
#endif
    }

    #region Copy
    public static void Copy(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        clipboardCache = text;

#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLCopyToClipboard(text);
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidClipboard.CopyToClipboard(text);
#elif UNITY_IOS && !UNITY_EDITOR
        _iOSCopyToClipboard(text);
#else
        GUIUtility.systemCopyBuffer = text;
#endif

        Debug.Log($"Copied to clipboard: {text}");
    }
    #endregion

    #region Paste
    public static void Paste(Action<string> callback)
    {
        if (callback == null) return;

#if UNITY_WEBGL && !UNITY_EDITOR
        pasteCallback = callback;
        WebGLPasteFromClipboard(instance.gameObject.name, nameof(OnWebGLPaste));
#else
        string text = GetClipboardText();
        clipboardCache = text;
        callback.Invoke(text);
#endif
    }

    /// <summary>
    /// Synchronously returns the current clipboard text.
    /// On WebGL, browser clipboard access is asynchronous, so this returns the
    /// last cached value instead of the live clipboard contents; use the
    /// callback-based Paste(Action&lt;string&gt;) overload on that platform for
    /// an up-to-date result.
    /// </summary>
    public static string Paste()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return clipboardCache;
#else
        string text = GetClipboardText();
        clipboardCache = text;
        return text;
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private void OnWebGLPaste(string text)
    {
        clipboardCache = text;
        pasteCallback?.Invoke(text);
        pasteCallback = null;
    }
#endif
    #endregion

    #region Helpers
    public static string GetClipboardText()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return clipboardCache;
#elif UNITY_ANDROID && !UNITY_EDITOR
        return AndroidClipboard.PasteFromClipboard() ?? "";
#elif UNITY_IOS && !UNITY_EDITOR
        try
        {
            return _iOSHasClipboardContent() ? _iOSPasteFromClipboard() : "";
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"iOS clipboard failed: {ex.Message}");
            return "";
        }
#else
        return GUIUtility.systemCopyBuffer ?? "";
#endif
    }

    public static string GetCachedClipboard()
    {
        return clipboardCache;
    }
    #endregion
}
