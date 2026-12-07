/// <summary>
/// Central constants for the Bluetooth Low Energy (BLE) layer, so no values are hard-coded in place.
/// </summary>
public static class BluetoothConstants
{
    // GATT service advertised by the host (peripheral). Joiners scan filtered by this UUID.
    public const string ServiceUuid = "A23E07B8-D2CA-4D25-93DE-B940573170CD";
    // Joiner -> host. Write / write-without-response.
    public const string RxCharacteristicUuid = "764EDFC7-CDAF-40F9-A550-30D7E5F850E7";
    // Host -> joiner. Notify.
    public const string TxCharacteristicUuid = "3F581B61-2385-4197-88EB-24F9EB0F4B09";

    // Advertised local name is DeviceNamePrefix + session code, e.g. "GA-7KQX" (iOS hosts).
    public const string DeviceNamePrefix = "GA-";
    public const int SessionCodeLength = 4;
    // Excludes ambiguous characters (0/O, 1/I/L) so codes can be read aloud or typed safely.
    public const string SessionCodeAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    // Android hosts advertise the session code as manufacturer data instead of renaming the phone.
    // 0xFFFF is the Bluetooth SIG company ID reserved for internal/testing use.
    public const int AdvertisingManufacturerId = 0xFFFF;
    public const string AndroidAdvertiserClassName = "com.gatewayadventure.ble.GaBleAdvertiser";

    // ATT MTU values. Usable payload per packet = MTU - AttHeaderBytes.
    public const int DefaultMtu = 23;
    public const int RequestedMtu = 185;
    public const int AttHeaderBytes = 3;
    // type (1) + messageId (2) + chunkIndex (2) + chunkCount (2).
    public const int MessageHeaderBytes = 7;

    public const float ScanTimeoutSeconds = 15f;
    public const float ConnectTimeoutSeconds = 10f;
    // Bumped whenever the wire format changes; peers with a different version are disconnected.
    // v2: Hello carries the sender's max packet size; file transfer messages added.
    public const byte ProtocolVersion = 2;
}
