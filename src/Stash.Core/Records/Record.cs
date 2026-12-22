namespace Stash.Core.Records;

public sealed class Record : IEquatable<Record>
{
    public RecordType Type {get; }
    public ReadOnlyMemory<byte> Key { get; }
    public ReadOnlyMemory<byte> Value { get; }

    public Record(RecordType type, ReadOnlySpan<byte> key, ReadOnlySpan<byte> value)
    {
        if(type is not (RecordType.Put or RecordType.Delete))
        {
            throw new ArgumentException("Unknown record type. ", nameof(type));
        }

        if(key.Length is 0 or > RecordCodec.MaxKeySize)
        {
            throw new ArgumentException("Invalid key length. ", nameof(key));

        }

        if(value.Length > RecordCodec.MaxValueSize)
        {
            throw new ArgumentException("Value is too larget. ", nameof(value));
        }

        if(type == RecordType.Delete && !value.IsEmpty)
        {
            throw new ArgumentException("Delete records cannot contain a value. ", nameof(type));
        }

        Type = type;
        Key = key.ToArray(); // defensive copying 
        Value = value.ToArray();

    }

    public bool Equals(Record? other) => 
        other is not null &&
        Type == other.Type &&
        Key.Span.SequenceEqual(other.Key.Span) &&
        Value.Span.SequenceEqual(other.Value.Span);

    public override bool Equals(object? obj)
    {
        return Equals(obj as Record);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Type);
        hash.Add(Key.Length);
        hash.AddBytes(Key.Span);
        hash.AddBytes(Value.Span);
        return hash.ToHashCode();
    }
}