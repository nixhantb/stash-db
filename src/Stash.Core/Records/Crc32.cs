namespace Stash.Core.Records;

public static class Crc32
{
    private const uint Polynomial = 0xEDB88320;
    public static uint Compute(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;

        foreach(byte b in data)
        {
            crc ^=b;
            for(int bit = 0; bit < 8; bit++)
            {
                bool lowBitSet = (crc & 1) !=0;
                crc >>= 1;
                if (lowBitSet)
                {
                    crc^=Polynomial;
                }
            }
        }
        return crc ^ 0xFFFFFFFF;
    }
}