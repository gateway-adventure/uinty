using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Owns the Bluetooth transport, the message codec, session state and message routing.
/// Single entry point for the bool test now, and for adventure transfer and groups later
/// (those register their own handlers through RegisterHandler).
/// </summary>
public class BluetoothSessionManager : MonoBehaviour
{
    /// <summary>High-level session state.</summary>
    public enum SessionState { Uninitialized, Ready, Hosting, Scanning, Connecting, Connected, Error }

    private const int HelloVersionByteCount = 1;
    private const int HelloHeaderByteCount = HelloVersionByteCount + BluetoothBinary.UInt16Size;
    private const byte BoolTrueByte = 1;
    private const byte BoolFalseByte = 0;
    private const int BoolPayloadLength = 1;

    [Tooltip("Editor only: loop sent packets back as received and fake a 'GA-TEST' host, so the UI and codec can be tested without devices.")]
    public bool useEditorLoopback = true;

    private IBluetoothTransport transport;
    private readonly BluetoothMessageCodec codec = new BluetoothMessageCodec();
    private readonly Dictionary<BluetoothMessageType, Action<string, byte[]>> handlersByType =
        new Dictionary<BluetoothMessageType, Action<string, byte[]>>();
    private readonly List<BluetoothPeer> discoveredPeers = new List<BluetoothPeer>();
    private readonly List<BluetoothPeer> connectedPeers = new List<BluetoothPeer>();

    private bool isHosting;
    private string pendingSessionCode;
    private Coroutine scanTimeoutRoutine;
    private bool isShutDown;

    /// <summary>Current session state.</summary>
    public SessionState State { get; private set; } = SessionState.Uninitialized;

    /// <summary>Code advertised as "GA-XXXX" while hosting; empty otherwise.</summary>
    public string SessionCode { get; private set; } = string.Empty;

    /// <summary>Hosts found by the current or last scan.</summary>
    public IReadOnlyList<BluetoothPeer> DiscoveredPeers => discoveredPeers;

    /// <summary>Peers currently connected (the host when joining; joiners when hosting).</summary>
    public IReadOnlyList<BluetoothPeer> ConnectedPeers => connectedPeers;

    /// <summary>True when running on real BLE hardware (false in the Editor and on WebGL).</summary>
    public bool IsHardwareSupported => transport != null && transport.IsSupported;

    /// <summary>True while at least one peer is connected and messages can be sent.</summary>
    public bool IsConnected => State == SessionState.Connected;

    /// <summary>True while this device is the host (peripheral). Hosts send by notification and must pace packets.</summary>
    public bool IsHosting => isHosting;

    /// <summary>Largest payload that still fits in a single packet (no codec chunking), or 0 without a transport.</summary>
    public int MaxSinglePacketPayloadBytes => transport == null ? 0 : transport.MaxPayloadBytes - BluetoothConstants.MessageHeaderBytes;

    public event Action<SessionState> StateChanged;
    public event Action<BluetoothPeer> PeerDiscovered;
    public event Action<BluetoothPeer> PeerConnected;
    public event Action<BluetoothPeer> PeerDisconnected;
    /// <summary>Raised with (sender display name, value).</summary>
    public event Action<string, bool> BoolReceived;
    public event Action<string> ErrorRaised;

    private void Awake()
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && GA_BLE_SHATALMIC
        transport = new ShatalmicBleTransport(this);
#else
        transport = new NullBluetoothTransport(useEditorLoopback);
#endif
        transport.PeerDiscovered += HandlePeerDiscovered;
        transport.PeerConnected += HandlePeerConnected;
        transport.PeerDisconnected += HandlePeerDisconnected;
        transport.PacketReceived += HandlePacketReceived;
        transport.TransportError += HandleTransportError;

        RegisterHandler(BluetoothMessageType.Hello, HandleHelloMessage);
        RegisterHandler(BluetoothMessageType.BoolTest, HandleBoolTestMessage);
    }

    private void OnDestroy()
    {
        ShutdownTransport();
    }

    private void OnApplicationQuit()
    {
        ShutdownTransport();
    }

    /// <summary>Requests permissions and initializes the BLE stack. Moves to Ready on success.</summary>
    public void InitializeBluetooth()
    {
        if (State != SessionState.Uninitialized && State != SessionState.Error)
        {
            Debug.LogWarning($"Bluetooth: InitializeBluetooth ignored in state {State}.");
            return;
        }

        BluetoothPermissions.Request(isGranted =>
        {
            // Editor/WebGL report false; loopback still works there, so let the transport decide.
            if (!isGranted && transport.IsSupported)
            {
                RaiseError("Bluetooth permissions were not granted.");
                SetState(SessionState.Error);
                return;
            }
            transport.Initialize(
                () => SetState(SessionState.Ready),
                error =>
                {
                    RaiseError(error);
                    SetState(SessionState.Error);
                });
        });
    }

    /// <summary>Generates a session code and advertises as "GA-XXXX" so joiners can find this device.</summary>
    public void StartHosting()
    {
        if (State != SessionState.Ready)
        {
            Debug.LogWarning($"Bluetooth: StartHosting ignored in state {State}.");
            return;
        }
        SessionCode = GenerateSessionCode();
        isHosting = true;
        SetState(SessionState.Hosting);
        transport.StartHosting(BluetoothConstants.DeviceNamePrefix + SessionCode);
    }

    /// <summary>Scans for hosts for ScanTimeoutSeconds. Results arrive through PeerDiscovered.</summary>
    public void StartScanning()
    {
        if (State != SessionState.Ready && State != SessionState.Scanning)
        {
            Debug.LogWarning($"Bluetooth: StartScanning ignored in state {State}.");
            return;
        }
        BeginScan(null);
    }

    /// <summary>Connects to a host discovered by a scan.</summary>
    public void ConnectToPeer(BluetoothPeer peer)
    {
        if (peer == null)
        {
            Debug.LogWarning("Bluetooth: ConnectToPeer called with a null peer.");
            return;
        }
        if (State != SessionState.Ready && State != SessionState.Scanning)
        {
            Debug.LogWarning($"Bluetooth: ConnectToPeer ignored in state {State}.");
            return;
        }
        StopScanInternal();
        pendingSessionCode = null;
        SetState(SessionState.Connecting);
        transport.Connect(peer.DeviceId);
    }

    /// <summary>
    /// Scans and auto-connects to the host advertising "GA-" + sessionCode.
    /// Future QR entry point (deep link "bt/join/XXXX").
    /// </summary>
    public void ConnectToSessionCode(string sessionCode)
    {
        if (string.IsNullOrWhiteSpace(sessionCode))
        {
            Debug.LogWarning("Bluetooth: ConnectToSessionCode called with an empty code.");
            return;
        }
        if (State != SessionState.Ready && State != SessionState.Scanning)
        {
            Debug.LogWarning($"Bluetooth: ConnectToSessionCode ignored in state {State}.");
            return;
        }
        BeginScan(sessionCode.Trim().ToUpperInvariant());
    }

    /// <summary>Stops scanning/hosting and disconnects every peer. Returns to Ready.</summary>
    public void DisconnectAll()
    {
        if (State == SessionState.Uninitialized || State == SessionState.Error)
        {
            Debug.LogWarning($"Bluetooth: DisconnectAll ignored in state {State}.");
            return;
        }
        StopScanInternal();
        pendingSessionCode = null;
        foreach (BluetoothPeer peer in connectedPeers.ToArray()) transport.Disconnect(peer.DeviceId);
        if (isHosting) transport.StopHosting();
        isHosting = false;
        SessionCode = string.Empty;
        SetState(SessionState.Ready);
    }

    /// <summary>
    /// Encodes and sends a message, chunked to the transport's packet size.
    /// A null targetDeviceId broadcasts to every connected peer.
    /// </summary>
    public void SendMessage(BluetoothMessageType type, byte[] payload, string targetDeviceId = null)
    {
        if (State != SessionState.Connected)
        {
            Debug.LogWarning($"Bluetooth: SendMessage({type}) ignored in state {State}.");
            return;
        }
        SendMessageInternal(type, payload, targetDeviceId);
    }

    /// <summary>Sends a BoolTest message with a 1-byte payload to every connected peer.</summary>
    public void SendBool(bool value)
    {
        SendMessage(BluetoothMessageType.BoolTest, new[] { value ? BoolTrueByte : BoolFalseByte });
    }

    /// <summary>Registers the handler for a message type, replacing any previous one. Handler receives (senderDeviceId, payload).</summary>
    public void RegisterHandler(BluetoothMessageType type, Action<string, byte[]> handler)
    {
        if (handler == null) return;
        handlersByType[type] = handler;
    }

    /// <summary>Removes the handler for a message type if it is the registered one.</summary>
    public void UnregisterHandler(BluetoothMessageType type, Action<string, byte[]> handler)
    {
        if (handlersByType.TryGetValue(type, out var registered) && registered == handler) handlersByType.Remove(type);
    }

    private void BeginScan(string sessionCodeToJoin)
    {
        StopScanInternal();
        pendingSessionCode = sessionCodeToJoin;
        discoveredPeers.Clear();
        SetState(SessionState.Scanning);
        scanTimeoutRoutine = StartCoroutine(ScanTimeout());
        transport.StartScan();
    }

    private IEnumerator ScanTimeout()
    {
        yield return new WaitForSecondsRealtime(BluetoothConstants.ScanTimeoutSeconds);
        scanTimeoutRoutine = null;
        if (State != SessionState.Scanning) yield break;
        transport.StopScan();
        if (!string.IsNullOrEmpty(pendingSessionCode)) RaiseError($"No host found with code {pendingSessionCode}.");
        pendingSessionCode = null;
        SetState(SessionState.Ready);
    }

    private void StopScanInternal()
    {
        if (scanTimeoutRoutine != null) StopCoroutine(scanTimeoutRoutine);
        scanTimeoutRoutine = null;
        if (State == SessionState.Scanning) transport.StopScan();
    }

    private void HandlePeerDiscovered(BluetoothPeer peer)
    {
        if (State != SessionState.Scanning) return;
        if (discoveredPeers.Exists(existing => existing.DeviceId == peer.DeviceId)) return;
        discoveredPeers.Add(peer);
        PeerDiscovered?.Invoke(peer);

        if (!string.IsNullOrEmpty(pendingSessionCode) && peer.SessionCode == pendingSessionCode) ConnectToPeer(peer);
    }

    private void HandlePeerConnected(BluetoothPeer peer)
    {
        if (!connectedPeers.Exists(existing => existing.DeviceId == peer.DeviceId)) connectedPeers.Add(peer);
        SetState(SessionState.Connected);
        PeerConnected?.Invoke(peer);
        SendMessageInternal(BluetoothMessageType.Hello, BuildHelloPayload(), peer.DeviceId);
    }

    private void HandlePeerDisconnected(BluetoothPeer peer)
    {
        codec.ClearSender(peer.DeviceId);
        connectedPeers.RemoveAll(existing => existing.DeviceId == peer.DeviceId);
        PeerDisconnected?.Invoke(peer);
        if (connectedPeers.Count > 0) return;
        if (State == SessionState.Connected || State == SessionState.Connecting)
            SetState(isHosting ? SessionState.Hosting : SessionState.Ready);
    }

    private void HandlePacketReceived(string senderId, byte[] packet)
    {
        if (!codec.TryDecode(senderId, packet, out BluetoothMessageType type, out byte[] payload)) return;
        if (!handlersByType.TryGetValue(type, out var handler))
        {
            Debug.LogWarning($"Bluetooth: no handler for message type {type}.");
            return;
        }
        try
        {
            handler(senderId, payload);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Bluetooth: handler for {type} threw: {exception}");
        }
    }

    private void HandleTransportError(string message)
    {
        RaiseError(message);
        if (State == SessionState.Connecting) SetState(isHosting ? SessionState.Hosting : SessionState.Ready);
    }

    private void HandleHelloMessage(string senderId, byte[] payload)
    {
        if (payload == null || payload.Length < HelloVersionByteCount)
        {
            Debug.LogWarning("Bluetooth: malformed Hello received.");
            return;
        }
        byte remoteVersion = payload[0];
        if (remoteVersion != BluetoothConstants.ProtocolVersion || payload.Length < HelloHeaderByteCount)
        {
            Debug.LogWarning($"Bluetooth: peer uses protocol v{remoteVersion}, expected v{BluetoothConstants.ProtocolVersion}. Disconnecting.");
            RaiseError($"The other device runs a different app version (protocol v{remoteVersion}). Update both devices.");
            transport.Disconnect(senderId);
            return;
        }
        int remoteMaxPayloadBytes = BluetoothBinary.ReadUInt16(payload, HelloVersionByteCount);
        string remoteName = Encoding.UTF8.GetString(payload, HelloHeaderByteCount, payload.Length - HelloHeaderByteCount);
        transport.SetPeerMaxPayloadBytes(senderId, remoteMaxPayloadBytes);

        BluetoothPeer peer = FindConnectedPeer(senderId);
        if (peer != null && !string.IsNullOrEmpty(remoteName)) peer.DisplayName = remoteName;
        Debug.Log($"Bluetooth: Hello from '{remoteName}' (v{remoteVersion}, {remoteMaxPayloadBytes}-byte packets).");
    }

    private void HandleBoolTestMessage(string senderId, byte[] payload)
    {
        if (payload == null || payload.Length < BoolPayloadLength)
        {
            Debug.LogWarning("Bluetooth: malformed BoolTest received.");
            return;
        }
        bool value = payload[0] != BoolFalseByte;
        BluetoothPeer peer = FindConnectedPeer(senderId);
        BoolReceived?.Invoke(peer != null ? peer.DisplayName : senderId, value);
    }

    private void SendMessageInternal(BluetoothMessageType type, byte[] payload, string targetDeviceId)
    {
        List<byte[]> packets;
        try
        {
            packets = codec.Encode(type, payload, transport.MaxPayloadBytes);
        }
        catch (ArgumentException exception)
        {
            RaiseError(exception.Message);
            return;
        }
        foreach (byte[] packet in packets) transport.SendPacket(targetDeviceId, packet);
    }

    private byte[] BuildHelloPayload()
    {
        byte[] nameBytes = Encoding.UTF8.GetBytes(SystemInfo.deviceName ?? string.Empty);
        int maxPayloadBytes = Mathf.Clamp(transport.MaxPayloadBytes, 0, ushort.MaxValue);
        var payload = new byte[HelloHeaderByteCount + nameBytes.Length];
        payload[0] = BluetoothConstants.ProtocolVersion;
        BluetoothBinary.WriteUInt16(payload, HelloVersionByteCount, (ushort)maxPayloadBytes);
        Buffer.BlockCopy(nameBytes, 0, payload, HelloHeaderByteCount, nameBytes.Length);
        return payload;
    }

    private static string GenerateSessionCode()
    {
        var builder = new StringBuilder(BluetoothConstants.SessionCodeLength);
        for (int index = 0; index < BluetoothConstants.SessionCodeLength; index++)
        {
            int alphabetIndex = UnityEngine.Random.Range(0, BluetoothConstants.SessionCodeAlphabet.Length);
            builder.Append(BluetoothConstants.SessionCodeAlphabet[alphabetIndex]);
        }
        return builder.ToString();
    }

    private BluetoothPeer FindConnectedPeer(string deviceId)
    {
        return connectedPeers.Find(peer => peer.DeviceId == deviceId);
    }

    private void SetState(SessionState newState)
    {
        if (State == newState) return;
        State = newState;
        StateChanged?.Invoke(newState);
    }

    private void RaiseError(string message)
    {
        Debug.LogWarning($"Bluetooth: {message}");
        ErrorRaised?.Invoke(message);
    }

    private void ShutdownTransport()
    {
        if (isShutDown || transport == null) return;
        isShutDown = true;
        transport.Shutdown();
    }
}
