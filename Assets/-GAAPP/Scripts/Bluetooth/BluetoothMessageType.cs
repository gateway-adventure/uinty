/// <summary>
/// Message types carried in the first header byte of every Bluetooth packet.
/// </summary>
public enum BluetoothMessageType : byte
{
    /// <summary>Handshake sent on connect. Payload: ProtocolVersion byte + ushort max packet bytes + UTF-8 device name.</summary>
    Hello = 1,
    /// <summary>Single bool test. Payload: 1 byte (0 = false, 1 = true).</summary>
    BoolTest = 2,

    // File transfer (BluetoothFileTransfer). Used by adventure sharing.
    /// <summary>Sender -> receiver: transfer id, size, CRC32, block size, content kind, file name.</summary>
    TransferOffer = 10,
    /// <summary>Receiver -> sender: transfer id. Sender starts streaming blocks.</summary>
    TransferAccept = 11,
    /// <summary>Sender -> receiver: transfer id, block index, block bytes. Always a single packet.</summary>
    TransferChunk = 12,
    /// <summary>Receiver -> sender: transfer id, status (CRC verified or failed).</summary>
    TransferComplete = 13,
    /// <summary>Either side: transfer id, role flag, UTF-8 reason.</summary>
    TransferCancel = 14,
    /// <summary>Receiver -> sender: transfer id, next expected block index, gap flag.</summary>
    TransferAck = 15,

    // Reserved for adventure groups (not handled yet).
    GroupJoin = 20,
    GroupState = 21,
    GroupProgress = 22,
    GroupLeave = 23,
}
