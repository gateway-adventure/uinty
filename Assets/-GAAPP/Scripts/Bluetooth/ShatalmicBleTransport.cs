// Requires the Shatalmic "Bluetooth LE for iOS, tvOS and Android" asset AND the scripting define
// GA_BLE_SHATALMIC (Player Settings > Other Settings > Scripting Define Symbols, Android + iOS).
// The class compiles in the Editor too (so API mismatches surface early), but BluetoothSessionManager
// only instantiates it on Android/iOS devices.
#if GA_BLE_SHATALMIC
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// IBluetoothTransport implementation over Shatalmic's BluetoothLEHardwareInterface.
/// Host = peripheral (RX write characteristic, TX notify characteristic). Joiner = central.
/// This is the only class that references the plugin, so it can be swapped for a custom native plugin.
/// </summary>
public class ShatalmicBleTransport : IBluetoothTransport
{
    // Shatalmic peripheral writes don't identify the writing central, so every inbound central shares this id.
    // Good for 1:1 tests; groups will need a sender id inside the payload (e.g. in GroupJoin).
    public const string HostInboundPeerId = "central";

    private const string BluetoothOffMessage = "Bluetooth is turned off. Turn it on and try again.";
    private const string PermissionDeniedMessage = "Bluetooth permission was denied. Allow it in the system settings.";
    private const string NotSupportedMessage = "This device does not support Bluetooth LE.";
    private const string ConnectTimeoutMessage = "Connection timed out.";
    private const string HostNotFoundMessage = "Host does not expose the Gateway Adventure Bluetooth service.";

    // Plugin error substrings (lower-case) used to translate native errors into clear messages.
    private static readonly string[] BluetoothOffErrorHints = { "not enabled", "powered off", "poweredoff", "turned off" };
    private static readonly string[] PermissionErrorHints = { "unauthorized", "permission" };
    private static readonly string[] NotSupportedErrorHints = { "not supported", "unsupported" };

    // CoreBluetooth throws "Characteristics with cached values must be read-only" (app crash) when a
    // writable/notifying characteristic is created with a non-nil value, so on iOS RX/TX start with no value.
    // Android has no such rule, and a 1-byte value avoids passing null through the JNI bridge.
#if UNITY_IOS
    private static readonly byte[] NoCachedCharacteristicValue = null;
    private const int NoCachedCharacteristicValueLength = 0;
#else
    private static readonly byte[] NoCachedCharacteristicValue = { 0 };
    private const int NoCachedCharacteristicValueLength = 1;
#endif

    // The plugin's Android peripheral adds the notification descriptor (0x2902) only when the characteristic's
    // *permissions* contain 0x10 (it checks permissions instead of the Notify property). Without that descriptor,
    // joiners can't subscribe (iOS: "CBATTErrorDomain Code=10 The attribute could not be found"), so on Android TX
    // also carries the write permission. TX stays non-writable: its properties don't include Write.
#if UNITY_ANDROID
    private const BluetoothLEHardwareInterface.CBAttributePermissions TxCharacteristicPermissions =
        BluetoothLEHardwareInterface.CBAttributePermissions.CBAttributePermissionsReadable
        | BluetoothLEHardwareInterface.CBAttributePermissions.CBAttributePermissionsWriteable;
#else
    private const BluetoothLEHardwareInterface.CBAttributePermissions TxCharacteristicPermissions =
        BluetoothLEHardwareInterface.CBAttributePermissions.CBAttributePermissionsReadable;
#endif

    private readonly MonoBehaviour coroutineHost;
    private readonly Dictionary<string, BluetoothPeer> discoveredPeers = new Dictionary<string, BluetoothPeer>();
    private readonly Dictionary<string, BluetoothPeer> connectedPeers = new Dictionary<string, BluetoothPeer>();
    private readonly Queue<byte[]> centralWriteQueue = new Queue<byte[]>();

    private bool isInitialized;
    private bool isHosting;
    private string connectingHostId;
    private string connectedHostId;
    private bool isCentralWriteInFlight;
    private int negotiatedMtu = BluetoothConstants.DefaultMtu;
    private int hostNotifyPayloadBytes = DefaultPayloadBytes;
    private Coroutine connectTimeoutRoutine;

    private const int DefaultPayloadBytes = BluetoothConstants.DefaultMtu - BluetoothConstants.AttHeaderBytes;
    private const int MaxNegotiatedPayloadBytes = BluetoothConstants.RequestedMtu - BluetoothConstants.AttHeaderBytes;

    public event Action<BluetoothPeer> PeerDiscovered;
    public event Action<BluetoothPeer> PeerConnected;
    public event Action<BluetoothPeer> PeerDisconnected;
    public event Action<string, byte[]> PacketReceived;
    public event Action<string> TransportError;

    /// <summary>Creates the transport. The host MonoBehaviour runs the connect-timeout coroutine.</summary>
    public ShatalmicBleTransport(MonoBehaviour coroutineHost)
    {
        this.coroutineHost = coroutineHost;
    }

    /// <summary>True: Shatalmic supports both BLE roles on Android and iOS.</summary>
    public bool IsSupported => true;

    /// <summary>
    /// As host we can't read a central's MTU natively, so notifications use the size the joiner reported
    /// in its Hello (default 20 bytes until then). As joiner we use the MTU negotiated with the host.
    /// </summary>
    public int MaxPayloadBytes => isHosting ? hostNotifyPayloadBytes : negotiatedMtu - BluetoothConstants.AttHeaderBytes;

    /// <summary>Host only: adopts the joiner's reported packet size for notifications (clamped to the requested MTU).</summary>
    public void SetPeerMaxPayloadBytes(string deviceId, int maxPayloadBytes)
    {
        if (!isHosting) return;
        hostNotifyPayloadBytes = Mathf.Clamp(maxPayloadBytes, DefaultPayloadBytes, MaxNegotiatedPayloadBytes);
    }

    /// <summary>Starts the plugin as both central and peripheral.</summary>
    public void Initialize(Action onReady, Action<string> onError)
    {
        if (isInitialized)
        {
            onReady?.Invoke();
            return;
        }

        bool hasReportedResult = false;
        BluetoothLEHardwareInterface.Initialize(true, true,
            () =>
            {
                isInitialized = true;
                hasReportedResult = true;
                onReady?.Invoke();
            },
            error =>
            {
                string message = TranslateError(error);
                // The plugin keeps using this callback for every later error, so route those to TransportError.
                if (!hasReportedResult)
                {
                    hasReportedResult = true;
                    onError?.Invoke(message);
                    return;
                }
                HandleRuntimeError(message);
            });
    }

    /// <summary>Stops all activity and de-initializes the plugin.</summary>
    public void Shutdown()
    {
        if (!isInitialized) return;
        StopScan();
        StopHosting();
        BluetoothLEHardwareInterface.DisconnectAll();
        BluetoothLEHardwareInterface.DeInitialize(() => { });
        isInitialized = false;
        connectedPeers.Clear();
        discoveredPeers.Clear();
        connectedHostId = null;
        connectingHostId = null;
    }

    /// <summary>Creates the RX/TX characteristics and service, then advertises the session.</summary>
    public void StartHosting(string advertisedName)
    {
        if (!EnsureInitialized()) return;

        hostNotifyPayloadBytes = DefaultPayloadBytes;
#if UNITY_IOS
        // iOS advertises the local name, so joiners read the session code from "GA-XXXX".
        // (On Android this call renames the whole phone's Bluetooth name, so it is skipped there.)
        BluetoothLEHardwareInterface.PeripheralName(advertisedName);
#endif
        BluetoothLEHardwareInterface.RemoveServices();
        BluetoothLEHardwareInterface.RemoveCharacteristics();

        BluetoothLEHardwareInterface.CreateCharacteristic(
            BluetoothConstants.RxCharacteristicUuid,
            BluetoothLEHardwareInterface.CBCharacteristicProperties.CBCharacteristicPropertyWrite
                | BluetoothLEHardwareInterface.CBCharacteristicProperties.CBCharacteristicPropertyWriteWithoutResponse,
            BluetoothLEHardwareInterface.CBAttributePermissions.CBAttributePermissionsWriteable,
            NoCachedCharacteristicValue, NoCachedCharacteristicValueLength,
            OnHostRxWritten);

        BluetoothLEHardwareInterface.CreateCharacteristic(
            BluetoothConstants.TxCharacteristicUuid,
            BluetoothLEHardwareInterface.CBCharacteristicProperties.CBCharacteristicPropertyRead
                | BluetoothLEHardwareInterface.CBCharacteristicProperties.CBCharacteristicPropertyNotify,
            TxCharacteristicPermissions,
            NoCachedCharacteristicValue, NoCachedCharacteristicValueLength,
            OnHostRxWritten); // The plugin keeps a single write callback, so passing null here would clear the RX handler.

        BluetoothLEHardwareInterface.CreateService(BluetoothConstants.ServiceUuid, true, service => { });
#if UNITY_ANDROID
        // The plugin's StartAdvertising opens the GATT server, but its Android advertisement omits the
        // service UUID. Start it without the device name, then replace it with a correct advertisement.
        BluetoothLEHardwareInterface.StartAdvertising(() => { }, true, false);
        StartAndroidSessionAdvertisement(BluetoothPeer.ParseSessionCode(advertisedName));
#else
        BluetoothLEHardwareInterface.StartAdvertising(() => { isHosting = true; });
#endif
        isHosting = true;
    }

    /// <summary>Stops advertising and removes the service.</summary>
    public void StopHosting()
    {
        if (!isHosting) return;
        isHosting = false;
#if UNITY_ANDROID
        StopAndroidSessionAdvertisement();
#endif
        BluetoothLEHardwareInterface.StopAdvertising(() => { });
        BluetoothLEHardwareInterface.RemoveServices();
        BluetoothLEHardwareInterface.RemoveCharacteristics();
        if (connectedPeers.TryGetValue(HostInboundPeerId, out var inboundPeer)) RemoveConnectedPeer(inboundPeer);
    }

    /// <summary>Scans for hosts advertising the Gateway Adventure service.</summary>
    public void StartScan()
    {
        if (!EnsureInitialized()) return;
        discoveredPeers.Clear();
        BluetoothLEHardwareInterface.ScanForPeripheralsWithServices(
            new[] { BluetoothConstants.ServiceUuid },
            (address, name) => OnDeviceSeen(address, name, 0, null),
            (address, name, rssi, advertisingData) => OnDeviceSeen(address, name, rssi, advertisingData),
            false,
            true);
    }

    /// <summary>Stops scanning.</summary>
    public void StopScan()
    {
        if (!isInitialized) return;
        BluetoothLEHardwareInterface.StopScan();
    }

    /// <summary>Connects, finds the TX characteristic, requests MTU (Android) and subscribes.</summary>
    public void Connect(string deviceId)
    {
        if (!EnsureInitialized()) return;
        if (!string.IsNullOrEmpty(connectingHostId) || !string.IsNullOrEmpty(connectedHostId))
        {
            TransportError?.Invoke("Already connected or connecting to a host.");
            return;
        }

        StopScan();
        connectingHostId = deviceId;
        negotiatedMtu = BluetoothConstants.DefaultMtu;
        StartConnectTimeout(deviceId);

        bool hasFoundTxCharacteristic = false;
        BluetoothLEHardwareInterface.ConnectToPeripheral(deviceId,
            connectedAddress => { },
            (address, serviceUuid) => { },
            (address, serviceUuid, characteristicUuid) =>
            {
                if (hasFoundTxCharacteristic || address != connectingHostId) return;
                if (!UuidEquals(serviceUuid, BluetoothConstants.ServiceUuid)) return;
                if (!UuidEquals(characteristicUuid, BluetoothConstants.TxCharacteristicUuid)) return;
                hasFoundTxCharacteristic = true;
                NegotiateMtuThenSubscribe(address);
            },
            OnCentralDisconnected);
    }

    /// <summary>Disconnects a host (as joiner) or forgets an inbound central (as host).</summary>
    public void Disconnect(string deviceId)
    {
        if (deviceId == HostInboundPeerId)
        {
            if (connectedPeers.TryGetValue(deviceId, out var inboundPeer)) RemoveConnectedPeer(inboundPeer);
            return;
        }
        if (deviceId == connectingHostId) CancelConnectAttempt();
        if (!isInitialized) return;
        BluetoothLEHardwareInterface.DisconnectPeripheral(deviceId, OnCentralDisconnected);
    }

    /// <summary>
    /// Joiner: queues a write to the host's RX characteristic (with response, one at a time, so chunks
    /// arrive in order). Host: updates TX, which notifies every subscribed central.
    /// </summary>
    public void SendPacket(string deviceId, byte[] packet)
    {
        if (packet == null || packet.Length == 0) return;
        if (packet.Length > MaxPayloadBytes)
        {
            TransportError?.Invoke($"Packet rejected: {packet.Length} bytes exceeds the {MaxPayloadBytes}-byte limit.");
            return;
        }

        if (!string.IsNullOrEmpty(connectedHostId))
        {
            centralWriteQueue.Enqueue(packet);
            PumpCentralWriteQueue();
            return;
        }
        if (isHosting)
        {
            // Shatalmic notifies all subscribers; per-central targeting isn't exposed by the plugin.
            BluetoothLEHardwareInterface.UpdateCharacteristicValue(BluetoothConstants.TxCharacteristicUuid, packet, packet.Length);
            return;
        }
        TransportError?.Invoke("Cannot send: no peer connected.");
    }

    private void OnHostRxWritten(string characteristicUuid, byte[] data)
    {
        if (!isHosting || data == null) return;
        if (!connectedPeers.ContainsKey(HostInboundPeerId))
        {
            var inboundPeer = new BluetoothPeer(HostInboundPeerId, HostInboundPeerId) { IsConnected = true };
            connectedPeers[HostInboundPeerId] = inboundPeer;
            PeerConnected?.Invoke(inboundPeer);
        }
        PacketReceived?.Invoke(HostInboundPeerId, data);
    }

    private void OnDeviceSeen(string address, string name, int rssi, byte[] manufacturerData)
    {
        // iOS hosts advertise "GA-XXXX" as their name; Android hosts carry the code in manufacturer data
        // (their name is the phone's own Bluetooth name).
        string sessionCode = BluetoothPeer.ParseSessionCode(name);
        if (string.IsNullOrEmpty(sessionCode)) sessionCode = ParseSessionCodeFromManufacturerData(manufacturerData);
        if (string.IsNullOrEmpty(sessionCode)) return;

        if (discoveredPeers.TryGetValue(address, out var existingPeer))
        {
            if (rssi != 0) existingPeer.Rssi = rssi;
            return;
        }
        var peer = new BluetoothPeer(address, BluetoothConstants.DeviceNamePrefix + sessionCode, rssi);
        discoveredPeers[address] = peer;
        PeerDiscovered?.Invoke(peer);
    }

    /// <summary>
    /// Reads the session code from the last SessionCodeLength bytes of the manufacturer data
    /// (iOS includes the 2-byte company ID first). Returns empty when the bytes aren't a valid code.
    /// </summary>
    private static string ParseSessionCodeFromManufacturerData(byte[] manufacturerData)
    {
        if (manufacturerData == null || manufacturerData.Length < BluetoothConstants.SessionCodeLength) return string.Empty;
        var codeCharacters = new char[BluetoothConstants.SessionCodeLength];
        int codeStart = manufacturerData.Length - BluetoothConstants.SessionCodeLength;
        for (int index = 0; index < BluetoothConstants.SessionCodeLength; index++)
        {
            char character = (char)manufacturerData[codeStart + index];
            if (BluetoothConstants.SessionCodeAlphabet.IndexOf(character) < 0) return string.Empty;
            codeCharacters[index] = character;
        }
        return new string(codeCharacters);
    }

#if UNITY_ANDROID
    private void StartAndroidSessionAdvertisement(string sessionCode)
    {
        var codeBytes = new sbyte[sessionCode.Length];
        for (int index = 0; index < sessionCode.Length; index++) codeBytes[index] = (sbyte)sessionCode[index];
        try
        {
            using (var advertiserClass = new AndroidJavaClass(BluetoothConstants.AndroidAdvertiserClassName))
            {
                advertiserClass.CallStatic<bool>("start", BluetoothConstants.ServiceUuid, BluetoothConstants.AdvertisingManufacturerId, codeBytes);
            }
        }
        catch (Exception exception)
        {
            TransportError?.Invoke($"Could not start advertising: {exception.Message}");
        }
    }

    private static void StopAndroidSessionAdvertisement()
    {
        try
        {
            using (var advertiserClass = new AndroidJavaClass(BluetoothConstants.AndroidAdvertiserClassName))
            {
                advertiserClass.CallStatic("stop");
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Bluetooth: could not stop advertising: {exception.Message}");
        }
    }
#endif

    private void NegotiateMtuThenSubscribe(string address)
    {
#if UNITY_ANDROID
        BluetoothLEHardwareInterface.RequestMtu(address, BluetoothConstants.RequestedMtu, (mtuAddress, mtu) =>
        {
            negotiatedMtu = mtu > 0 ? mtu : BluetoothConstants.DefaultMtu;
            Subscribe(address);
        });
#else
        // iOS negotiates the MTU itself (typically 185+ on current devices).
        negotiatedMtu = BluetoothConstants.RequestedMtu;
        Subscribe(address);
#endif
    }

    private void Subscribe(string address)
    {
        BluetoothLEHardwareInterface.SubscribeCharacteristicWithDeviceAddress(address,
            BluetoothConstants.ServiceUuid, BluetoothConstants.TxCharacteristicUuid,
            (notifyAddress, characteristicUuid) => OnSubscribed(address),
            (notifyAddress, characteristicUuid, data) =>
            {
                if (data != null) PacketReceived?.Invoke(address, data);
            });
    }

    private void OnSubscribed(string address)
    {
        if (address != connectingHostId) return;
        StopConnectTimeout();
        connectingHostId = null;
        connectedHostId = address;

        if (!discoveredPeers.TryGetValue(address, out var peer)) peer = new BluetoothPeer(address, address);
        peer.IsConnected = true;
        connectedPeers[address] = peer;
        PeerConnected?.Invoke(peer);
    }

    private void OnCentralDisconnected(string address)
    {
        if (address == connectingHostId) CancelConnectAttempt();
        if (address == connectedHostId)
        {
            connectedHostId = null;
            centralWriteQueue.Clear();
            isCentralWriteInFlight = false;
        }
        if (connectedPeers.TryGetValue(address, out var peer)) RemoveConnectedPeer(peer);
    }

    private void PumpCentralWriteQueue()
    {
        if (isCentralWriteInFlight || centralWriteQueue.Count == 0 || string.IsNullOrEmpty(connectedHostId)) return;
        byte[] packet = centralWriteQueue.Dequeue();
        isCentralWriteInFlight = true;
        BluetoothLEHardwareInterface.WriteCharacteristic(connectedHostId,
            BluetoothConstants.ServiceUuid, BluetoothConstants.RxCharacteristicUuid,
            packet, packet.Length, true,
            characteristicUuid =>
            {
                isCentralWriteInFlight = false;
                PumpCentralWriteQueue();
            });
    }

    private void RemoveConnectedPeer(BluetoothPeer peer)
    {
        connectedPeers.Remove(peer.DeviceId);
        peer.IsConnected = false;
        PeerDisconnected?.Invoke(peer);
    }

    private void StartConnectTimeout(string deviceId)
    {
        StopConnectTimeout();
        if (coroutineHost != null) connectTimeoutRoutine = coroutineHost.StartCoroutine(ConnectTimeout(deviceId));
    }

    private void StopConnectTimeout()
    {
        if (connectTimeoutRoutine != null && coroutineHost != null) coroutineHost.StopCoroutine(connectTimeoutRoutine);
        connectTimeoutRoutine = null;
    }

    private IEnumerator ConnectTimeout(string deviceId)
    {
        yield return new WaitForSecondsRealtime(BluetoothConstants.ConnectTimeoutSeconds);
        connectTimeoutRoutine = null;
        if (connectingHostId != deviceId) yield break;
        CancelConnectAttempt();
        BluetoothLEHardwareInterface.DisconnectPeripheral(deviceId, address => { });
        TransportError?.Invoke(ConnectTimeoutMessage);
    }

    private void CancelConnectAttempt()
    {
        StopConnectTimeout();
        connectingHostId = null;
    }

    private void HandleRuntimeError(string message)
    {
        if (!string.IsNullOrEmpty(connectingHostId))
        {
            CancelConnectAttempt();
            message = string.IsNullOrEmpty(message) ? HostNotFoundMessage : message;
        }
        TransportError?.Invoke(message);
    }

    private bool EnsureInitialized()
    {
        if (isInitialized) return true;
        TransportError?.Invoke("Bluetooth is not initialized.");
        return false;
    }

    private static bool UuidEquals(string left, string right)
    {
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right)) return false;
        return string.Equals(BluetoothLEHardwareInterface.FullUUID(left), BluetoothLEHardwareInterface.FullUUID(right), StringComparison.OrdinalIgnoreCase);
    }

    private static string TranslateError(string nativeError)
    {
        string lowerError = (nativeError ?? string.Empty).ToLowerInvariant();
        if (ContainsAny(lowerError, BluetoothOffErrorHints)) return BluetoothOffMessage;
        if (ContainsAny(lowerError, PermissionErrorHints)) return PermissionDeniedMessage;
        if (ContainsAny(lowerError, NotSupportedErrorHints)) return NotSupportedMessage;
        return nativeError;
    }

    private static bool ContainsAny(string text, string[] hints)
    {
        foreach (string hint in hints)
        {
            if (text.Contains(hint)) return true;
        }
        return false;
    }
}
#endif
