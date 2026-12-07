using UnityEngine;
using System.Runtime.InteropServices;

public static class WebGLFileSystemSync
{
    #if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void SyncFilesystem();
    #endif

    public static void Sync()
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        SyncFilesystem();
        Debug.Log("📁 Syncing filesystem to IndexedDB...");
        #endif
    }
}
