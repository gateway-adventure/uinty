using System;

/// <summary>
/// A discovered or connected Bluetooth device.
/// </summary>
[Serializable]
public class BluetoothPeer
{
    /// <summary>Platform address (Android) or peripheral UUID (iOS).</summary>
    public string DeviceId;
    public string DisplayName;
    /// <summary>Session code parsed from a "GA-XXXX" name; empty when the name has no code.</summary>
    public string SessionCode;
    /// <summary>Signal strength in dBm (closer to 0 is stronger).</summary>
    public int Rssi;
    public bool IsConnected;

    /// <summary>Creates a peer and parses its session code from the advertised name.</summary>
    public BluetoothPeer(string deviceId, string displayName, int rssi = 0)
    {
        DeviceId = deviceId;
        DisplayName = displayName;
        SessionCode = ParseSessionCode(displayName);
        Rssi = rssi;
    }

    /// <summary>Returns the code after DeviceNamePrefix, or an empty string when the name isn't a GA device.</summary>
    public static string ParseSessionCode(string advertisedName)
    {
        if (!HasDevicePrefix(advertisedName)) return string.Empty;
        return advertisedName.Substring(BluetoothConstants.DeviceNamePrefix.Length).Trim().ToUpperInvariant();
    }

    /// <summary>True when the advertised name starts with DeviceNamePrefix.</summary>
    public static bool HasDevicePrefix(string advertisedName)
    {
        return !string.IsNullOrEmpty(advertisedName)
            && advertisedName.StartsWith(BluetoothConstants.DeviceNamePrefix, StringComparison.OrdinalIgnoreCase);
    }
}
