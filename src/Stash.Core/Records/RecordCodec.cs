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

        if (destination.Length < length)
        {
            throw new ArgumentException("Destination buffer is too small. ", nameof(destination));
        }

        destination[0] = (byte)record.Type;
        BinaryPrimitives.WriteUInt16LittleEndian(destination[1..], (ushort)record.Key.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[3..], (uint)record.Value.Length);

        record.Key.Span.CopyTo(destination[HeaderSize..]);
        record.Value.Span.CopyTo(destination[(HeaderSize + record.Key.Length)..]);

        return length;
    }

    public static DecodeStatus Decode(ReadOnlySpan<byte> source, out Record? record, out int bytesConsumed)
    {

        record = null;
        bytesConsumed = 0;

        if (source.Length < 1)
        {
            return DecodeStatus.Incomplete;
        }
        var type = (RecordType)source[0];

        if (type is not (RecordType.Put or RecordType.Delete))
        {
            return DecodeStatus.Malformed;
        }
        if (source.Length < HeaderSize)
        {
            return DecodeStatus.Incomplete;
        }

        int keyLength = BinaryPrimitives.ReadUInt16LittleEndian(source[1..]);
        uint rawValueLength = BinaryPrimitives.ReadUInt32LittleEndian(source[3..]);

        if (keyLength == 0 || keyLength > MaxKeySize)
        {
            return DecodeStatus.Malformed;
        }

        if (rawValueLength > MaxValueSize)
        {
            return DecodeStatus.Malformed;
        }


        if (type == RecordType.Delete && rawValueLength != 0)
        {
            return DecodeStatus.Malformed;
        }

        int valueLength = (int)rawValueLength;
        int requiredSize = HeaderSize + keyLength + valueLength;

        if (source.Length < requiredSize)
        {
            return DecodeStatus.Incomplete;
        }

        var key = source.Slice(HeaderSize, keyLength);

        var value = source.Slice(HeaderSize + keyLength, valueLength);


        record = new Record(type, key, value);
        bytesConsumed = requiredSize;

        return DecodeStatus.Complete;

    }
}