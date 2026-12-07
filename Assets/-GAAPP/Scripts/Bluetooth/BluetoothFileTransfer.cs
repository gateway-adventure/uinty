using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Reliable file transfer over BluetoothSessionManager (one outgoing and one incoming transfer at a time).
///
/// Flow: Offer (size, CRC32, block size) -> Accept -> blocks, each one single-packet TransferChunk ->
/// receiver acks every AckEveryBlocks blocks (go-back-N: out-of-order blocks are dropped and trigger a
/// "gap" ack, missing acks trigger a resend from the last acked block) -> receiver verifies the CRC
/// and sends Complete. Hosts send by notification, which can drop packets when sent too fast,
/// so hosts are paced to HostPacketsPerFrame.
/// </summary>
public class BluetoothFileTransfer : MonoBehaviour
{
    /// <summary>Which side of a transfer an event refers to.</summary>
    public enum TransferDirection { Sending, Receiving }

    /// <summary>What the file contains, so the right feature handles it on arrival.</summary>
    public enum ContentKind : byte { Generic = 0, AdventurePackage = 1 }

    // Flow control and timing.
    private const int WindowBlocks = 16;
    private const int AckEveryBlocks = 8;
    private const int HostPacketsPerFrame = 1;
    private const float AckTimeoutSeconds = 2.5f;
    private const int MaxConsecutiveTimeouts = 12;
    private const float OfferTimeoutSeconds = 6f;
    private const int MaxOfferAttempts = 3;
    private const float ReceiveIdleTimeoutSeconds = 30f;
    private const float ReplyMinIntervalSeconds = 0.3f;
    private const float FinishedTransferLingerSeconds = 10f;
    private const int DefaultMaxFileBytes = 25 * 1024 * 1024;

    // Wire layout (little-endian). Every message starts with the ushort transfer id.
    private const int TransferIdOffset = 0;
    private const int ChunkBlockIndexOffset = TransferIdOffset + BluetoothBinary.UInt16Size;
    private const int ChunkDataOffset = ChunkBlockIndexOffset + BluetoothBinary.UInt32Size;
    private const int OfferTotalBytesOffset = TransferIdOffset + BluetoothBinary.UInt16Size;
    private const int OfferCrcOffset = OfferTotalBytesOffset + BluetoothBinary.UInt32Size;
    private const int OfferBlockBytesOffset = OfferCrcOffset + BluetoothBinary.UInt32Size;
    private const int OfferKindOffset = OfferBlockBytesOffset + BluetoothBinary.UInt16Size;
    private const int OfferNameOffset = OfferKindOffset + 1;
    private const int AckNextBlockOffset = TransferIdOffset + BluetoothBinary.UInt16Size;
    private const int AckFlagOffset = AckNextBlockOffset + BluetoothBinary.UInt32Size;
    private const int AckLength = AckFlagOffset + 1;
    private const int StatusOffset = TransferIdOffset + BluetoothBinary.UInt16Size;
    private const int StatusMessageLength = StatusOffset + 1;
    private const int CancelReasonOffset = StatusOffset + 1;

    private const byte AckFlagProgress = 0;
    private const byte AckFlagGap = 1;
    private const byte CompleteStatusFailed = 0;
    private const byte CompleteStatusOk = 1;
    private const byte CancelFromSender = 0;
    private const byte CancelFromReceiver = 1;

    private const string NotConnectedMessage = "Not connected to another device.";
    private const string BusyMessage = "A transfer is already in progress.";
    private const string NoResponseMessage = "The other device did not respond.";
    private const string ConnectionLostMessage = "Connection lost.";
    private const string CorruptedMessage = "The file arrived corrupted (CRC mismatch).";
    private const string CancelledByUserMessage = "Cancelled.";
    private const string DeliveredMessage = "Delivered.";
    private const string ReceivedMessage = "Received.";

    [Tooltip("Session used to send and receive transfer messages.")]
    public BluetoothSessionManager sessionManager;

    [Tooltip("Largest file this device will send or accept.")]
    public int maxFileBytes = DefaultMaxFileBytes;

    private class OutgoingTransfer
    {
        public ushort Id;
        public string Name;
        public ContentKind Kind;
        public byte[] Data;
        public uint Crc;
        public int BlockBytes;
        public int BlockCount;
        public bool IsAccepted;
        public int NextBlockToSend;
        public int AckedBlocks;
        public float LastProgressTime;
        public int ConsecutiveTimeouts;
        public int OfferAttempts;
        public float OfferSentTime;
    }

    private class IncomingTransfer
    {
        public ushort Id;
        public string Name;
        public ContentKind Kind;
        public byte[] Buffer;
        public uint Crc;
        public int BlockBytes;
        public int BlockCount;
        public int NextExpectedBlock;
        public float LastActivityTime;
        public float LastReplyTime = float.NegativeInfinity;
        public bool IsFinished;
        public byte CompleteStatus;
    }

    private OutgoingTransfer outgoing;
    private IncomingTransfer incoming;
    private ushort nextTransferId;

    /// <summary>Raised with (direction, file name, bytes done, total bytes).</summary>
    public event Action<TransferDirection, string, long, long> ProgressChanged;

    /// <summary>Raised on the receiver once a file arrived and passed the CRC check: (kind, file name, bytes).</summary>
    public event Action<ContentKind, string, byte[]> FileReceived;

    /// <summary>Raised when a transfer ends: (direction, file name, success, message).</summary>
    public event Action<TransferDirection, string, bool, string> TransferFinished;

    /// <summary>True while a file is being sent.</summary>
    public bool IsSending => outgoing != null;

    /// <summary>True while a file is being received (not counting a finished one kept to answer duplicates).</summary>
    public bool IsReceiving => incoming != null && !incoming.IsFinished;

    private void OnEnable()
    {
        if (sessionManager == null)
        {
            Debug.LogWarning("BluetoothFileTransfer: sessionManager is not assigned.");
            return;
        }
        sessionManager.RegisterHandler(BluetoothMessageType.TransferOffer, HandleOffer);
        sessionManager.RegisterHandler(BluetoothMessageType.TransferAccept, HandleAccept);
        sessionManager.RegisterHandler(BluetoothMessageType.TransferChunk, HandleChunk);
        sessionManager.RegisterHandler(BluetoothMessageType.TransferAck, HandleAck);
        sessionManager.RegisterHandler(BluetoothMessageType.TransferComplete, HandleComplete);
        sessionManager.RegisterHandler(BluetoothMessageType.TransferCancel, HandleCancel);
        sessionManager.PeerDisconnected += HandlePeerDisconnected;
    }

    private void OnDisable()
    {
        if (sessionManager == null) return;
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferOffer, HandleOffer);
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferAccept, HandleAccept);
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferChunk, HandleChunk);
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferAck, HandleAck);
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferComplete, HandleComplete);
        sessionManager.UnregisterHandler(BluetoothMessageType.TransferCancel, HandleCancel);
        sessionManager.PeerDisconnected -= HandlePeerDisconnected;
    }

    /// <summary>
    /// Offers a file to the connected peer and streams it once accepted.
    /// Returns false (with errorMessage) when not connected, busy, empty or too large.
    /// </summary>
    public bool SendFile(byte[] data, string fileName, ContentKind kind, out string errorMessage)
    {
        errorMessage = null;
        if (sessionManager == null || !sessionManager.IsConnected) errorMessage = NotConnectedMessage;
        else if (outgoing != null) errorMessage = BusyMessage;
        else if (data == null || data.Length == 0) errorMessage = "The file is empty.";
        else if (data.Length > maxFileBytes) errorMessage = $"The file is too large ({FormatKilobytes(data.Length)}; limit {FormatKilobytes(maxFileBytes)}).";

        int blockBytes = sessionManager == null ? 0 : sessionManager.MaxSinglePacketPayloadBytes - ChunkDataOffset;
        if (errorMessage == null && blockBytes <= 0) errorMessage = "Bluetooth packets are too small for file transfer.";
        if (errorMessage != null) return false;

        outgoing = new OutgoingTransfer
        {
            Id = nextTransferId,
            Name = fileName ?? string.Empty,
            Kind = kind,
            Data = data,
            Crc = BluetoothBinary.ComputeCrc32(data),
            BlockBytes = blockBytes,
            BlockCount = (data.Length + blockBytes - 1) / blockBytes,
        };
        unchecked { nextTransferId++; }

        SendOffer(outgoing);
        ProgressChanged?.Invoke(TransferDirection.Sending, outgoing.Name, 0, data.Length);
        return true;
    }

    /// <summary>Cancels the outgoing transfer, if any, and tells the receiver.</summary>
    public void CancelSending()
    {
        if (outgoing == null) return;
        SendCancel(outgoing.Id, CancelFromSender, CancelledByUserMessage);
        FinishOutgoing(false, CancelledByUserMessage);
    }

    private void Update()
    {
        UpdateOutgoing();
        UpdateIncoming();
    }

    private void UpdateOutgoing()
    {
        OutgoingTransfer transfer = outgoing;
        if (transfer == null) return;
        float now = Time.realtimeSinceStartup;

        if (!transfer.IsAccepted)
        {
            if (now - transfer.OfferSentTime < OfferTimeoutSeconds) return;
            if (transfer.OfferAttempts >= MaxOfferAttempts) FinishOutgoing(false, NoResponseMessage);
            else SendOffer(transfer);
            return;
        }

        // Joiner writes are queued and acknowledged by the transport, so a whole window can be handed over;
        // host notifications are paced to avoid overflowing the native send queue.
        int packetBudget = sessionManager.IsHosting ? HostPacketsPerFrame : WindowBlocks;
        while (packetBudget > 0
               && outgoing == transfer
               && transfer.NextBlockToSend < transfer.BlockCount
               && transfer.NextBlockToSend < transfer.AckedBlocks + WindowBlocks)
        {
            SendBlock(transfer, transfer.NextBlockToSend);
            transfer.NextBlockToSend++;
            packetBudget--;
        }
        if (outgoing != transfer) return;

        if (now - transfer.LastProgressTime < AckTimeoutSeconds) return;
        transfer.ConsecutiveTimeouts++;
        transfer.LastProgressTime = now;
        if (transfer.ConsecutiveTimeouts > MaxConsecutiveTimeouts)
        {
            SendCancel(transfer.Id, CancelFromSender, NoResponseMessage);
            FinishOutgoing(false, NoResponseMessage);
            return;
        }
        // Go back to the last acknowledged block. If everything was acked but Complete never arrived,
        // resend the last block so the receiver repeats its Complete.
        transfer.NextBlockToSend = transfer.AckedBlocks >= transfer.BlockCount ? transfer.BlockCount - 1 : transfer.AckedBlocks;
    }

    private void UpdateIncoming()
    {
        IncomingTransfer transfer = incoming;
        if (transfer == null) return;
        float idleSeconds = Time.realtimeSinceStartup - transfer.LastActivityTime;
        if (transfer.IsFinished)
        {
            if (idleSeconds > FinishedTransferLingerSeconds) incoming = null;
            return;
        }
        if (idleSeconds < ReceiveIdleTimeoutSeconds) return;
        SendCancel(transfer.Id, CancelFromReceiver, NoResponseMessage);
        FinishIncoming(false, NoResponseMessage);
    }

    private void SendOffer(OutgoingTransfer transfer)
    {
        byte[] nameBytes = Encoding.UTF8.GetBytes(transfer.Name);
        var payload = new byte[OfferNameOffset + nameBytes.Length];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transfer.Id);
        BluetoothBinary.WriteUInt32(payload, OfferTotalBytesOffset, (uint)transfer.Data.Length);
        BluetoothBinary.WriteUInt32(payload, OfferCrcOffset, transfer.Crc);
        BluetoothBinary.WriteUInt16(payload, OfferBlockBytesOffset, (ushort)transfer.BlockBytes);
        payload[OfferKindOffset] = (byte)transfer.Kind;
        Buffer.BlockCopy(nameBytes, 0, payload, OfferNameOffset, nameBytes.Length);

        transfer.OfferAttempts++;
        transfer.OfferSentTime = Time.realtimeSinceStartup;
        sessionManager.SendMessage(BluetoothMessageType.TransferOffer, payload);
    }

    private void SendBlock(OutgoingTransfer transfer, int blockIndex)
    {
        int dataOffset = blockIndex * transfer.BlockBytes;
        int dataLength = Math.Min(transfer.BlockBytes, transfer.Data.Length - dataOffset);
        var payload = new byte[ChunkDataOffset + dataLength];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transfer.Id);
        BluetoothBinary.WriteUInt32(payload, ChunkBlockIndexOffset, (uint)blockIndex);
        Buffer.BlockCopy(transfer.Data, dataOffset, payload, ChunkDataOffset, dataLength);
        sessionManager.SendMessage(BluetoothMessageType.TransferChunk, payload);
    }

    private void SendAck(IncomingTransfer transfer, byte flag)
    {
        var payload = new byte[AckLength];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transfer.Id);
        BluetoothBinary.WriteUInt32(payload, AckNextBlockOffset, (uint)transfer.NextExpectedBlock);
        payload[AckFlagOffset] = flag;
        transfer.LastReplyTime = Time.realtimeSinceStartup;
        sessionManager.SendMessage(BluetoothMessageType.TransferAck, payload);
    }

    private void SendStatusMessage(BluetoothMessageType type, ushort transferId, byte status)
    {
        var payload = new byte[StatusMessageLength];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transferId);
        payload[StatusOffset] = status;
        sessionManager.SendMessage(type, payload);
    }

    private void SendCancel(ushort transferId, byte fromRole, string reason)
    {
        if (sessionManager == null || !sessionManager.IsConnected) return;
        byte[] reasonBytes = Encoding.UTF8.GetBytes(reason ?? string.Empty);
        var payload = new byte[CancelReasonOffset + reasonBytes.Length];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transferId);
        payload[StatusOffset] = fromRole;
        Buffer.BlockCopy(reasonBytes, 0, payload, CancelReasonOffset, reasonBytes.Length);
        sessionManager.SendMessage(BluetoothMessageType.TransferCancel, payload);
    }

    private void HandleOffer(string senderId, byte[] payload)
    {
        if (payload == null || payload.Length < OfferNameOffset) return;
        ushort transferId = BluetoothBinary.ReadUInt16(payload, TransferIdOffset);

        // A repeated offer means our Accept was lost: accept again without restarting.
        if (incoming != null && incoming.Id == transferId && !incoming.IsFinished)
        {
            sessionManager.SendMessage(BluetoothMessageType.TransferAccept, BuildIdPayload(transferId));
            return;
        }

        long totalBytes = BluetoothBinary.ReadUInt32(payload, OfferTotalBytesOffset);
        int blockBytes = BluetoothBinary.ReadUInt16(payload, OfferBlockBytesOffset);
        string fileName = Encoding.UTF8.GetString(payload, OfferNameOffset, payload.Length - OfferNameOffset);
        if (totalBytes <= 0 || totalBytes > maxFileBytes || blockBytes <= 0)
        {
            SendCancel(transferId, CancelFromReceiver, $"Rejected: the file is too large ({FormatKilobytes(totalBytes)}).");
            return;
        }

        if (IsReceiving) FinishIncoming(false, "Replaced by a new transfer.");
        incoming = new IncomingTransfer
        {
            Id = transferId,
            Name = fileName,
            Kind = (ContentKind)payload[OfferKindOffset],
            Buffer = new byte[totalBytes],
            Crc = BluetoothBinary.ReadUInt32(payload, OfferCrcOffset),
            BlockBytes = blockBytes,
            BlockCount = (int)((totalBytes + blockBytes - 1) / blockBytes),
            LastActivityTime = Time.realtimeSinceStartup,
        };
        sessionManager.SendMessage(BluetoothMessageType.TransferAccept, BuildIdPayload(transferId));
        ProgressChanged?.Invoke(TransferDirection.Receiving, fileName, 0, totalBytes);
    }

    private void HandleAccept(string senderId, byte[] payload)
    {
        OutgoingTransfer transfer = outgoing;
        if (transfer == null || transfer.IsAccepted || !HasTransferId(payload, transfer.Id)) return;
        transfer.IsAccepted = true;
        transfer.NextBlockToSend = 0;
        transfer.AckedBlocks = 0;
        transfer.LastProgressTime = Time.realtimeSinceStartup;
    }

    private void HandleChunk(string senderId, byte[] payload)
    {
        IncomingTransfer transfer = incoming;
        if (transfer == null || payload == null || payload.Length < ChunkDataOffset || !HasTransferId(payload, transfer.Id)) return;
        float now = Time.realtimeSinceStartup;

        if (transfer.IsFinished)
        {
            // The sender missed our Complete and is retrying; repeat it (rate-limited).
            if (now - transfer.LastReplyTime < ReplyMinIntervalSeconds) return;
            transfer.LastReplyTime = now;
            transfer.LastActivityTime = now;
            SendStatusMessage(BluetoothMessageType.TransferComplete, transfer.Id, transfer.CompleteStatus);
            return;
        }

        transfer.LastActivityTime = now;
        long blockIndex = BluetoothBinary.ReadUInt32(payload, ChunkBlockIndexOffset);
        if (blockIndex != transfer.NextExpectedBlock)
        {
            // Out of order (a block was lost) or a duplicate: tell the sender where we are, rate-limited.
            if (now - transfer.LastReplyTime >= ReplyMinIntervalSeconds)
                SendAck(transfer, blockIndex > transfer.NextExpectedBlock ? AckFlagGap : AckFlagProgress);
            return;
        }

        int dataOffset = transfer.NextExpectedBlock * transfer.BlockBytes;
        int expectedLength = Math.Min(transfer.BlockBytes, transfer.Buffer.Length - dataOffset);
        int dataLength = payload.Length - ChunkDataOffset;
        if (dataLength != expectedLength)
        {
            SendCancel(transfer.Id, CancelFromReceiver, "Received a malformed block.");
            FinishIncoming(false, "Received a malformed block.");
            return;
        }
        Buffer.BlockCopy(payload, ChunkDataOffset, transfer.Buffer, dataOffset, dataLength);
        transfer.NextExpectedBlock++;
        ProgressChanged?.Invoke(TransferDirection.Receiving, transfer.Name, dataOffset + dataLength, transfer.Buffer.Length);

        if (transfer.NextExpectedBlock < transfer.BlockCount)
        {
            if (transfer.NextExpectedBlock % AckEveryBlocks == 0) SendAck(transfer, AckFlagProgress);
            return;
        }
        CompleteIncoming(transfer);
    }

    private void CompleteIncoming(IncomingTransfer transfer)
    {
        bool isValid = BluetoothBinary.ComputeCrc32(transfer.Buffer) == transfer.Crc;
        transfer.IsFinished = true;
        transfer.CompleteStatus = isValid ? CompleteStatusOk : CompleteStatusFailed;
        SendAck(transfer, AckFlagProgress);
        SendStatusMessage(BluetoothMessageType.TransferComplete, transfer.Id, transfer.CompleteStatus);

        if (!isValid)
        {
            TransferFinished?.Invoke(TransferDirection.Receiving, transfer.Name, false, CorruptedMessage);
            return;
        }
        byte[] fileBytes = transfer.Buffer;
        // Keep the finished record (to answer late duplicates) but release the buffer.
        transfer.Buffer = Array.Empty<byte>();
        try
        {
            FileReceived?.Invoke(transfer.Kind, transfer.Name, fileBytes);
        }
        catch (Exception exception)
        {
            Debug.LogError($"BluetoothFileTransfer: FileReceived handler threw: {exception}");
        }
        TransferFinished?.Invoke(TransferDirection.Receiving, transfer.Name, true, ReceivedMessage);
    }

    private void HandleAck(string senderId, byte[] payload)
    {
        OutgoingTransfer transfer = outgoing;
        if (transfer == null || payload == null || payload.Length < AckLength || !HasTransferId(payload, transfer.Id)) return;
        int nextExpectedBlock = (int)Math.Min(BluetoothBinary.ReadUInt32(payload, AckNextBlockOffset), (uint)transfer.BlockCount);

        if (nextExpectedBlock > transfer.AckedBlocks)
        {
            transfer.AckedBlocks = nextExpectedBlock;
            transfer.LastProgressTime = Time.realtimeSinceStartup;
            transfer.ConsecutiveTimeouts = 0;
            long bytesDone = Math.Min((long)transfer.AckedBlocks * transfer.BlockBytes, transfer.Data.Length);
            ProgressChanged?.Invoke(TransferDirection.Sending, transfer.Name, bytesDone, transfer.Data.Length);
        }
        if (transfer.NextBlockToSend < transfer.AckedBlocks || payload[AckFlagOffset] == AckFlagGap)
            transfer.NextBlockToSend = transfer.AckedBlocks;
    }

    private void HandleComplete(string senderId, byte[] payload)
    {
        OutgoingTransfer transfer = outgoing;
        if (transfer == null || payload == null || payload.Length < StatusMessageLength || !HasTransferId(payload, transfer.Id)) return;
        bool isDelivered = payload[StatusOffset] == CompleteStatusOk;
        if (isDelivered) ProgressChanged?.Invoke(TransferDirection.Sending, transfer.Name, transfer.Data.Length, transfer.Data.Length);
        FinishOutgoing(isDelivered, isDelivered ? DeliveredMessage : CorruptedMessage);
    }

    private void HandleCancel(string senderId, byte[] payload)
    {
        if (payload == null || payload.Length < CancelReasonOffset) return;
        ushort transferId = BluetoothBinary.ReadUInt16(payload, TransferIdOffset);
        string reason = Encoding.UTF8.GetString(payload, CancelReasonOffset, payload.Length - CancelReasonOffset);
        string message = string.IsNullOrEmpty(reason) ? "Cancelled by the other device." : $"Other device: {reason}";

        if (payload[StatusOffset] == CancelFromReceiver)
        {
            if (outgoing != null && outgoing.Id == transferId) FinishOutgoing(false, message);
        }
        else if (incoming != null && incoming.Id == transferId && !incoming.IsFinished)
        {
            FinishIncoming(false, message);
        }
    }

    private void HandlePeerDisconnected(BluetoothPeer peer)
    {
        if (sessionManager.ConnectedPeers.Count > 0) return;
        if (outgoing != null) FinishOutgoing(false, ConnectionLostMessage);
        if (IsReceiving) FinishIncoming(false, ConnectionLostMessage);
        incoming = null;
    }

    private void FinishOutgoing(bool isSuccess, string message)
    {
        OutgoingTransfer transfer = outgoing;
        if (transfer == null) return;
        outgoing = null;
        TransferFinished?.Invoke(TransferDirection.Sending, transfer.Name, isSuccess, message);
    }

    private void FinishIncoming(bool isSuccess, string message)
    {
        IncomingTransfer transfer = incoming;
        if (transfer == null) return;
        incoming = null;
        TransferFinished?.Invoke(TransferDirection.Receiving, transfer.Name, isSuccess, message);
    }

    private static byte[] BuildIdPayload(ushort transferId)
    {
        var payload = new byte[BluetoothBinary.UInt16Size];
        BluetoothBinary.WriteUInt16(payload, TransferIdOffset, transferId);
        return payload;
    }

    private static bool HasTransferId(byte[] payload, ushort transferId)
    {
        return payload != null
            && payload.Length >= BluetoothBinary.UInt16Size
            && BluetoothBinary.ReadUInt16(payload, TransferIdOffset) == transferId;
    }

    /// <summary>Formats a byte count as kilobytes for status messages.</summary>
    public static string FormatKilobytes(long byteCount)
    {
        const float BytesPerKilobyte = 1024f;
        return $"{byteCount / BytesPerKilobyte:0.#} KB";
    }
}
