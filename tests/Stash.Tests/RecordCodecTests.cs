using System.Buffers.Binary;
using Stash.Core.Records;

namespace Stash.Tests;

public class RecordCodecTests
{
    [Fact]
    public void Encode_Put_MatchesBytes()
    {
        var record = new Core.Records.Record(RecordType.Put, "name"u8, "Alice"u8);
        var buffer = new byte[RecordCodec.GetEncodingLength(record)];
        int written = RecordCodec.Encode(record, buffer);

        Assert.Equal(16, written);
        Assert.Equal("010400050000006E616D65416C696365", Convert.ToHexString(buffer));


    }

    [Fact]
    public void Encode_Delete_Matches_Bytes()
    {
        var record = new Core.Records.Record(RecordType.Delete, "name"u8, []);
        var buffer = new byte[RecordCodec.GetEncodingLength(record)];

        int written = RecordCodec.Encode(record, buffer);
        Assert.Equal(11, written);
        Assert.Equal("020400000000006E616D65", Convert.ToHexString(buffer));

    }

    [Fact]
    public void Encode_MaxSizes_WritesExactlyOneRecord()
    {
        byte[] key = Enumerable.Range(0, RecordCodec.MaxKeySize).Select(i => (byte)i).ToArray();
        byte[] value = new byte[RecordCodec.MaxValueSize];

        Array.Fill(value, (byte)0xAB);
        var record = new Core.Records.Record(RecordType.Put, key, value);

        int length = 7 + key.Length + value.Length;
        var buffer = new byte[length + 8];
        Array.Fill(buffer, (byte)0xEE);

        int written = RecordCodec.Encode(record, buffer);

        Assert.Equal(length, written);
        Assert.Equal(new byte[] { 1, 0x00, 0x04, 0x00, 0x00, 0xA0, 0x00 }, buffer[..7]);
        Assert.True(buffer.AsSpan(7, key.Length).SequenceEqual(key));
        Assert.True(buffer.AsSpan(7 + key.Length, value.Length).SequenceEqual(value));
        Assert.All(buffer[length..], b => Assert.Equal(0xEE, b));
    }

    [Fact]
    public void Encode_EveryShortBuffer_ThrowsAndWriteNothing()
    {
        var record = new Core.Records.Record(RecordType.Put, "name"u8, "nishant"u8);
        for (int i = 0; i < RecordCodec.GetEncodingLength(record); i++)
        {
            var buffer = new byte[i];
            Assert.Throws<ArgumentException>(() => RecordCodec.Encode(record, buffer));
            Assert.All(buffer, b => Assert.Equal(0, b));
        }
    }

    [Fact]
    public void Encode_RandomRecords_FollowByteMap()
    {
        const int seed = 123456;
        var random = new Random(seed);

        for (int i = 0; i < 10_0000; i++)
        {
            var type = random.Next(2) == 0 ? RecordType.Put : RecordType.Delete;
            var key = new byte[random.Next(1, RecordCodec.MaxKeySize + 1)];

            var value = new byte[type == RecordType.Put ? random.Next(0, 4096) : 0];
            random.NextBytes(key);
            random.NextBytes(value);

            var buffer = new byte[7 + key.Length + value.Length];
            int written = RecordCodec.Encode(new Core.Records.Record(type, key, value), buffer);

            bool matches = written == buffer.Length &&
                buffer[0] == (byte)type &&
                BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(1)) == key.Length &&
                BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(3)) == value.Length &&
                buffer.AsSpan(7, key.Length).SequenceEqual(key) &&
                buffer.AsSpan(7 + key.Length).SequenceEqual(value);

            Assert.True(matches, $"Failed with seed {seed}, iteration{i}");

        }
    }

    [Theory]
    [InlineData(RecordType.Put, 0, 1)]
    [InlineData(RecordType.Put, RecordCodec.MaxKeySize + 1, 1)]
    [InlineData(RecordType.Put, 1, RecordCodec.MaxValueSize + 1)]
    [InlineData(RecordType.Delete, 1, 1)]
    [InlineData((RecordType)0, 1, 0)]
    [InlineData((RecordType)3, 1, 0)]
    [InlineData((RecordType)255, 1, 0)]
    public void Constructor_InvalidRecord_Throws(RecordType type, int keyLength, int valueLength)
    {
        Assert.Throws<ArgumentException>(() =>
            new Core.Records.Record(type, new byte[keyLength], new byte[valueLength]));
    }

    [Fact]
    public void Constructor_CopiesInput()
    {
        byte[] key = [1];
        byte[] value = [2];
        var record = new Core.Records.Record(RecordType.Put, key, value);

        key[0] = 9;
        value[0] = 9;

        Assert.Equal(1, record.Key.Span[0]);
        Assert.Equal(2, record.Value.Span[0]);
    }

    [Fact]
    public void Decode_EveryPrefix_IsIncomplete()
    {
        byte[] full = Convert.FromHexString("010400050000006E616D65416C696365");

        for (int i = 0; i < full.Length; i++)
        {
            var status = RecordCodec.Decode(full.AsSpan(0, i), out var record, out int consumed);

            Assert.Equal(DecodeStatus.Incomplete, status);
            Assert.Null(record);
            Assert.Equal(0, consumed);

        }
    }
    [Fact]
    public void Decode_GoldenBytes_IgnoresTrailingData()
    {
        byte[] bytes = Convert.FromHexString("010400050000006E616D65416C696365FFFF");

        var status = RecordCodec.Decode(bytes, out var record, out int consumed);

        Assert.Equal(DecodeStatus.Complete, status);
        Assert.Equal(new Core.Records.Record(RecordType.Put, "name"u8, "Alice"u8), record);
        Assert.Equal(16, consumed);
    }


    [Fact]
    public void Decode_EveryUnknownType_IsMalformed()
    {
        for (int type = 0; type <= 255; type++)
        {
            if (type is 1 or 2) continue;

            var status = RecordCodec.Decode([(byte)type], out var record, out int consumed);

            Assert.Equal(DecodeStatus.Malformed, status);
            Assert.Null(record);
            Assert.Equal(0, consumed);
        }
    }
    [Theory]
    [InlineData("01000000000000")] 
    [InlineData("01010400000000")] 
    [InlineData("0101000100A000")] 
    [InlineData("010100FFFFFFFF")] 
    [InlineData("01010000000080")] 
    [InlineData("02010001000000")] 
    public void Decode_BadHeader_IsMalformed(string hex)
    {
        var status = RecordCodec.Decode(
            Convert.FromHexString(hex), out var record, out int consumed);

        Assert.Equal(DecodeStatus.Malformed, status);
        Assert.Null(record);
        Assert.Equal(0, consumed);
    }

}