/// <summary>
/// Little-endian integer packing and CRC32 shared by the Bluetooth codec and protocols.
/// </summary>
public static class BluetoothBinary
{
    private const int BitsPerByte = 8;
    private const int ByteMask = 0xFF;
    private const int UInt16ByteCount = 2;
    private const int UInt32ByteCount = 4;
    private const uint Crc32Polynomial = 0xEDB88320u;
    private const uint Crc32InitialValue = 0xFFFFFFFFu;
    private const int Crc32TableSize = 256;
    private const int BitsPerCrcStep = 8;

    private static readonly uint[] Crc32Table = BuildCrc32Table();

    /// <summary>Bytes used by WriteUInt16/ReadUInt16.</summary>
    public const int UInt16Size = UInt16ByteCount;

    /// <summary>Bytes used by WriteUInt32/ReadUInt32.</summary>
    public const int UInt32Size = UInt32ByteCount;

    /// <summary>Writes value at offset as 2 little-endian bytes.</summary>
    public static void WriteUInt16(byte[] buffer, int offset, ushort value)
    {
        buffer[offset] = (byte)(value & ByteMask);
        buffer[offset + 1] = (byte)((value >> BitsPerByte) & ByteMask);
    }

    /// <summary>Reads 2 little-endian bytes at offset.</summary>
    public static ushort ReadUInt16(byte[] buffer, int offset)
    {
        return (ushort)(buffer[offset] | (buffer[offset + 1] << BitsPerByte));
    }

    /// <summary>Writes value at offset as 4 little-endian bytes.</summary>
    public static void WriteUInt32(byte[] buffer, int offset, uint value)
    {
        for (int index = 0; index < UInt32ByteCount; index++)
            buffer[offset + index] = (byte)((value >> (BitsPerByte * index)) & ByteMask);
    }

    /// <summary>Reads 4 little-endian bytes at offset.</summary>
    public static uint ReadUInt32(byte[] buffer, int offset)
    {
        uint value = 0;
        for (int index = 0; index < UInt32ByteCount; index++)
            value |= (uint)buffer[offset + index] << (BitsPerByte * index);
        return value;
    }

    /// <summary>Standard CRC-32 (IEEE 802.3, as used by ZIP) of the whole buffer.</summary>
    public static uint ComputeCrc32(byte[] data)
    {
        uint crc = Crc32InitialValue;
        if (data != null)
        {
            foreach (byte value in data) crc = Crc32Table[(crc ^ value) & ByteMask] ^ (crc >> BitsPerCrcStep);
        }
        return ~crc;
    }

    private static uint[] BuildCrc32Table()
    {
        var table = new uint[Crc32TableSize];
        for (uint entry = 0; entry < Crc32TableSize; entry++)
        {
            uint value = entry;
            for (int bit = 0; bit < BitsPerCrcStep; bit++)
                value = (value & 1u) != 0 ? Crc32Polynomial ^ (value >> 1) : value >> 1;
            table[entry] = value;
        }
        return table;
    }
}
