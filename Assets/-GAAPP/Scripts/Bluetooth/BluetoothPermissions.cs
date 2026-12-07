using System;
using System.Collections.Generic;

/// <summary>
/// Requests the runtime permissions BLE needs. Android 12+ needs SCAN/CONNECT/ADVERTISE at runtime;
/// iOS prompts by itself on the first BLE initialization; Editor/WebGL have no BLE.
/// </summary>
public static class BluetoothPermissions
{
    private const string BluetoothScanPermission = "android.permission.BLUETOOTH_SCAN";
    private const string BluetoothConnectPermission = "android.permission.BLUETOOTH_CONNECT";
    private const string BluetoothAdvertisePermission = "android.permission.BLUETOOTH_ADVERTISE";

    private static readonly string[] RequiredAndroidPermissions =
    {
        BluetoothScanPermission,
        BluetoothConnectPermission,
        BluetoothAdvertisePermission,
    };

    /// <summary>Requests the required permissions and reports whether all of them were granted.</summary>
    public static void Request(Action<bool> onComplete)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        RequestAndroid(onComplete);
#elif UNITY_IOS && !UNITY_EDITOR
        onComplete?.Invoke(true);
#else
        onComplete?.Invoke(false);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void RequestAndroid(Action<bool> onComplete)
    {
        var missingPermissions = new List<string>();
        foreach (string permission in RequiredAndroidPermissions)
        {
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission)) missingPermissions.Add(permission);
        }
        if (missingPermissions.Count == 0)
        {
            onComplete?.Invoke(true);
            return;
        }

        int answeredCount = 0;
        bool isCompleted = false;
        void Finish()
        {
            if (isCompleted) return;
            isCompleted = true;
            onComplete?.Invoke(AreAllGranted());
        }
        void OnAnswered(string permission)
        {
            answeredCount++;
            if (answeredCount >= missingPermissions.Count) Finish();
        }

        var callbacks = new UnityEngine.Android.PermissionCallbacks();
        callbacks.PermissionGranted += OnAnswered;
        callbacks.PermissionDenied += OnAnswered;
        callbacks.PermissionRequestDismissed += permission => Finish();
        UnityEngine.Android.Permission.RequestUserPermissions(missingPermissions.ToArray(), callbacks);
    }

    private static bool AreAllGranted()
    {
        foreach (string permission in RequiredAndroidPermissions)
        {
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission)) return false;
        }
        return true;
    }
#endif
}
