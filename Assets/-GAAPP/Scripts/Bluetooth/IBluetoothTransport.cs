using System;

/// <summary>
/// Platform-neutral BLE transport contract. Game code never talks to a native plugin directly.
/// All events must be raised on the Unity main thread.
/// </summary>
public interface IBluetoothTransport
{
    /// <summary>False on platforms without BLE support (Editor, WebGL).</summary>
    bool IsSupported { get; }

    /// <summary>Largest packet SendPacket accepts right now (negotiated MTU - ATT header).</summary>
    int MaxPayloadBytes { get; }

    /// <summary>Starts the native BLE stack in both central and peripheral roles.</summary>
    void Initialize(Action onReady, Action<string> onError);

    /// <summary>Stops everything and releases the native BLE stack.</summary>
    void Shutdown();

    /// <summary>Peripheral role: creates the GATT service and advertises with the given local name.</summary>
    void StartHosting(string advertisedName);

    /// <summary>Peripheral role: stops advertising and removes the GATT service.</summary>
    void StopHosting();

    /// <summary>Central role: scans for hosts advertising BluetoothConstants.ServiceUuid.</summary>
    void StartScan();

    /// <summary>Central role: stops scanning.</summary>
    void StopScan();

    /// <summary>Central role: connects to a host, negotiates MTU and subscribes to its TX characteristic.</summary>
    void Connect(string deviceId);

    /// <summary>Disconnects a single peer.</summary>
    void Disconnect(string deviceId);

    /// <summary>Sends one raw packet. A null deviceId broadcasts to every connected peer.</summary>
    void SendPacket(string deviceId, byte[] packet);

    /// <summary>
    /// Tells the transport the largest packet a peer reported it can receive (from Hello).
    /// Hosts can't read a central's MTU natively, so this lets them use larger notifications.
    /// </summary>
    void SetPeerMaxPayloadBytes(string deviceId, int maxPayloadBytes);

    event Action<BluetoothPeer> PeerDiscovered;
    event Action<BluetoothPeer> PeerConnected;
    event Action<BluetoothPeer> PeerDisconnected;
    /// <summary>Raised with (senderDeviceId, packet).</summary>
    event Action<string, byte[]> PacketReceived;
    event Action<string> TransportError;
}
