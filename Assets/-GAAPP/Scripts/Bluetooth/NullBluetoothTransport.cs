using System;

/// <summary>
/// Transport used in the Editor and on WebGL, where BLE isn't available. Every call raises
/// TransportError, unless loopback mode is on: then a fake host is "discovered" and every sent
/// packet is echoed straight back as received, so the panel and codec can be tested without devices.
/// </summary>
public class NullBluetoothTransport : IBluetoothTransport
{
    private const string NotSupportedMessage = "Bluetooth not supported on this platform";
    private const string LoopbackDeviceId = "loopback-device";
    private const string LoopbackSessionCode = "TEST";
    private const int LoopbackRssi = -40;

    private readonly bool isLoopbackEnabled;
    private BluetoothPeer loopbackPeer;

    public event Action<BluetoothPeer> PeerDiscovered;
    public event Action<BluetoothPeer> PeerConnected;
    public event Action<BluetoothPeer> PeerDisconnected;
    public event Action<string, byte[]> PacketReceived;
    public event Action<string> TransportError;

    /// <summary>Creates the transport. Loopback is only honoured inside the Unity Editor.</summary>
    public NullBluetoothTransport(bool enableEditorLoopback)
    {
#if UNITY_EDITOR
        isLoopbackEnabled = enableEditorLoopback;
#else
        isLoopbackEnabled = false;
#endif
    }

    /// <summary>Always false: this transport never touches real hardware.</summary>
    public bool IsSupported => false;

    /// <summary>Typical negotiated BLE payload size, so loopback exercises the same chunking as a real connection.</summary>
    public int MaxPayloadBytes => BluetoothConstants.RequestedMtu - BluetoothConstants.AttHeaderBytes;

    /// <summary>No-op: loopback always uses MaxPayloadBytes.</summary>
    public void SetPeerMaxPayloadBytes(string deviceId, int maxPayloadBytes) { }

    /// <summary>Succeeds only in loopback mode.</summary>
    public void Initialize(Action onReady, Action<string> onError)
    {
        if (isLoopbackEnabled) onReady?.Invoke();
        else onError?.Invoke(NotSupportedMessage);
    }

    /// <summary>Drops the loopback peer.</summary>
    public void Shutdown()
    {
        loopbackPeer = null;
    }

    /// <summary>Loopback: no-op. Otherwise raises TransportError.</summary>
    public void StartHosting(string advertisedName)
    {
        if (!isLoopbackEnabled) RaiseNotSupported();
    }

    /// <summary>No-op.</summary>
    public void StopHosting() { }

    /// <summary>Loopback: immediately discovers a fake "GA-TEST" host.</summary>
    public void StartScan()
    {
        if (!isLoopbackEnabled)
        {
            RaiseNotSupported();
            return;
        }
        loopbackPeer = new BluetoothPeer(LoopbackDeviceId, BluetoothConstants.DeviceNamePrefix + LoopbackSessionCode, LoopbackRssi);
        PeerDiscovered?.Invoke(loopbackPeer);
    }

    /// <summary>No-op.</summary>
    public void StopScan() { }

    /// <summary>Loopback: connects to the fake host instantly.</summary>
    public void Connect(string deviceId)
    {
        if (!isLoopbackEnabled || loopbackPeer == null || loopbackPeer.DeviceId != deviceId)
        {
            RaiseNotSupported();
            return;
        }
        loopbackPeer.IsConnected = true;
        PeerConnected?.Invoke(loopbackPeer);
    }

    /// <summary>Loopback: disconnects the fake host.</summary>
    public void Disconnect(string deviceId)
    {
        if (loopbackPeer == null || !loopbackPeer.IsConnected) return;
        loopbackPeer.IsConnected = false;
        PeerDisconnected?.Invoke(loopbackPeer);
    }

    /// <summary>Loopback: echoes the packet back as if the fake host had sent it.</summary>
    public void SendPacket(string deviceId, byte[] packet)
    {
        if (!isLoopbackEnabled || loopbackPeer == null || !loopbackPeer.IsConnected)
        {
            RaiseNotSupported();
            return;
        }
        if (packet == null || packet.Length > MaxPayloadBytes)
        {
            TransportError?.Invoke($"Packet rejected: {packet?.Length ?? 0} bytes exceeds {MaxPayloadBytes}");
            return;
        }
        PacketReceived?.Invoke(loopbackPeer.DeviceId, (byte[])packet.Clone());
    }

    private void RaiseNotSupported()
    {
        TransportError?.Invoke(NotSupportedMessage);
    }
}
