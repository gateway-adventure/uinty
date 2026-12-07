using System;
using System.Collections.Generic;

/// <summary>
/// Frames, splits and reassembles Bluetooth messages. Transport-independent.
/// Header (7 bytes, little-endian): byte type | ushort messageId | ushort chunkIndex | ushort chunkCount.
/// </summary>
public class BluetoothMessageCodec
{
    private const int TypeOffset = 0;
    private const int MessageIdOffset = 1;
    private const int ChunkIndexOffset = 3;
    private const int ChunkCountOffset = 5;

    private ushort nextMessageId;
    private readonly Dictionary<string, Dictionary<ushort, PartialMessage>> partialMessagesBySender =
        new Dictionary<string, Dictionary<ushort, PartialMessage>>();

    private class PartialMessage
    {
        public BluetoothMessageType Type;
        public byte[][] Chunks;
        public int ReceivedCount;
    }

    /// <summary>
    /// Splits a payload into packets of at most maxPacketBytes, each with its own header.
    /// An empty payload produces one header-only packet.
    /// </summary>
    public List<byte[]> Encode(BluetoothMessageType type, byte[] payload, int maxPacketBytes)
    {
        int chunkDataBytes = maxPacketBytes - BluetoothConstants.MessageHeaderBytes;
        if (chunkDataBytes <= 0)
            throw new ArgumentException($"maxPacketBytes ({maxPacketBytes}) must exceed the {BluetoothConstants.MessageHeaderBytes}-byte header.");

        payload = payload ?? Array.Empty<byte>();
        int chunkCount = Math.Max(1, (payload.Length + chunkDataBytes - 1) / chunkDataBytes);
        if (chunkCount > ushort.MaxValue)
            throw new ArgumentException($"Payload of {payload.Length} bytes needs {chunkCount} chunks; the maximum is {ushort.MaxValue}.");

        ushort messageId = nextMessageId;
        unchecked { nextMessageId++; }

        var packets = new List<byte[]>(chunkCount);
        for (int chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
        {
            int dataOffset = chunkIndex * chunkDataBytes;
            int dataLength = Math.Min(chunkDataBytes, payload.Length - dataOffset);
            var packet = new byte[BluetoothConstants.MessageHeaderBytes + dataLength];
            packet[TypeOffset] = (byte)type;
            WriteUInt16(packet, MessageIdOffset, messageId);
            WriteUInt16(packet, ChunkIndexOffset, (ushort)chunkIndex);
            WriteUInt16(packet, ChunkCountOffset, (ushort)chunkCount);
            Buffer.BlockCopy(payload, dataOffset, packet, BluetoothConstants.MessageHeaderBytes, dataLength);
            packets.Add(packet);
        }
        return packets;
    }

    /// <summary>
    /// Buffers one packet per (senderId, messageId). Returns true with the full payload once every
    /// chunk of that message has arrived. Malformed and duplicate packets are dropped.
    /// </summary>
    public bool TryDecode(string senderId, byte[] packet, out BluetoothMessageType type, out byte[] payload)
    {
        type = default;
        payload = null;
        if (packet == null || packet.Length < BluetoothConstants.MessageHeaderBytes) return false;

        var packetType = (BluetoothMessageType)packet[TypeOffset];
        ushort messageId = ReadUInt16(packet, MessageIdOffset);
        ushort chunkIndex = ReadUInt16(packet, ChunkIndexOffset);
        ushort chunkCount = ReadUInt16(packet, ChunkCountOffset);
        if (chunkCount == 0 || chunkIndex >= chunkCount) return false;

        int dataLength = packet.Length - BluetoothConstants.MessageHeaderBytes;
        var chunkData = new byte[dataLength];
        Buffer.BlockCopy(packet, BluetoothConstants.MessageHeaderBytes, chunkData, 0, dataLength);

        // Fast path: single-chunk messages (e.g. BoolTest, Hello) never touch the buffers.
        if (chunkCount == 1)
        {
            type = packetType;
            payload = chunkData;
            return true;
        }

        string senderKey = senderId ?? string.Empty;
        if (!partialMessagesBySender.TryGetValue(senderKey, out var partialMessages))
        {
            partialMessages = new Dictionary<ushort, PartialMessage>();
            partialMessagesBySender[senderKey] = partialMessages;
        }

        // A reused messageId with a different shape means the old message was abandoned; restart it.
        if (!partialMessages.TryGetValue(messageId, out var partial)
            || partial.Type != packetType
            || partial.Chunks.Length != chunkCount)
        {
            partial = new PartialMessage { Type = packetType, Chunks = new byte[chunkCount][] };
            partialMessages[messageId] = partial;
        }

        if (partial.Chunks[chunkIndex] != null) return false;
        partial.Chunks[chunkIndex] = chunkData;
        partial.ReceivedCount++;
        if (partial.ReceivedCount < chunkCount) return false;

        partialMessages.Remove(messageId);
        type = partial.Type;
        payload = Concatenate(partial.Chunks);
        return true;
    }

    /// <summary>Drops all partial buffers for a sender, e.g. when that peer disconnects.</summary>
    public void ClearSender(string senderId)
    {
        partialMessagesBySender.Remove(senderId ?? string.Empty);
    }

    private static byte[] Concatenate(byte[][] chunks)
    {
        int totalLength = 0;
        foreach (byte[] chunk in chunks) totalLength += chunk.Length;
        var result = new byte[totalLength];
        int offset = 0;
        foreach (byte[] chunk in chunks)
        {
            Buffer.BlockCopy(chunk, 0, result, offset, chunk.Length);
            offset += chunk.Length;
        }
        return result;
    }

    private static void WriteUInt16(byte[] buffer, int offset, ushort value) => BluetoothBinary.WriteUInt16(buffer, offset, value);

    private static ushort ReadUInt16(byte[] buffer, int offset) => BluetoothBinary.ReadUInt16(buffer, offset);
}
