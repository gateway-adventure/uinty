#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

/// <summary>
/// Adds the Bluetooth usage descriptions iOS requires to the generated Xcode Info.plist.
/// Keys already written by another post-process (e.g. the BLE plugin) are left untouched.
/// </summary>
public static class BluetoothIosPostProcess
{
    // Runs after the plugin's own post-process steps so existing values win.
    private const int PostProcessOrder = 1001;
    private const string InfoPlistFileName = "Info.plist";
    private const string BluetoothAlwaysUsageKey = "NSBluetoothAlwaysUsageDescription";
    // Only read on iOS 12 and older; harmless on newer versions.
    private const string BluetoothPeripheralUsageKey = "NSBluetoothPeripheralUsageDescription";
    private const string BluetoothUsageDescription =
        "Gateway Adventure uses Bluetooth to connect to nearby players so you can share adventures and play together.";

    /// <summary>Writes the Bluetooth usage keys into Info.plist for iOS builds.</summary>
    [PostProcessBuild(PostProcessOrder)]
    public static void OnPostprocessBuild(BuildTarget buildTarget, string buildPath)
    {
        if (buildTarget != BuildTarget.iOS) return;

        string plistPath = Path.Combine(buildPath, InfoPlistFileName);
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        SetIfMissing(plist.root, BluetoothAlwaysUsageKey, BluetoothUsageDescription);
        SetIfMissing(plist.root, BluetoothPeripheralUsageKey, BluetoothUsageDescription);

        plist.WriteToFile(plistPath);
    }

    private static void SetIfMissing(PlistElementDict root, string key, string value)
    {
        if (root.values.ContainsKey(key)) return;
        root.SetString(key, value);
    }
}
#endif
