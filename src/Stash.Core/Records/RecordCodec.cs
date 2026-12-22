using System.Buffers.Binary;

namespace Stash.Core.Records;

public static class RecordCodec
{
    public const int HeaderSize = 7;
    public const int MaxKeySize = 1024;
    
    public const int MaxValueSize = 10 * 1024 * 1024;

    public static int GetEncodingLength(Record record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return HeaderSize + record.Key.Length + record.Value.Length;
    }

    public static int Encode(Record record, Span<byte> destination)
    {
        int length = GetEncodingLength(record);

        if(destination.Length < length)
        {
            throw new ArgumentException("Destination buffer is too small. ", nameof(destination));
        }

        destination[0]=(byte)record.Type;
        BinaryPrimitives.WriteUInt16LittleEndian(destination[1..], (ushort)record.Key.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[3..], (uint)record.Value.Length);

        record.Key.Span.CopyTo(destination[HeaderSize..]);
        record.Value.Span.CopyTo(destination[(HeaderSize + record.Key.Length)..]);

        return length;
    }
}