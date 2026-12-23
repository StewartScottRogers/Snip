namespace Snip.Miller.Decompression;

/// <summary>The checksum zlib uses.</summary>
internal static class Adler32
{
    private const uint Modulus = 65521;

    /// <summary>So many bytes fit in the sums before they must be reduced.</summary>
    private const int LongestRun = 5552;

    /// <summary>Continues a checksum.</summary>
    /// <param name="checksum">The checksum of the bytes before, 1 when there are none.</param>
    /// <param name="data">The next bytes.</param>
    /// <returns>The checksum of all of them.</returns>
    public static uint Append(uint checksum, ReadOnlySpan<byte> data)
    {
        uint sum = checksum & 0xFFFF;
        uint sumOfSums = checksum >> 16;
        while (!data.IsEmpty)
        {
            ReadOnlySpan<byte> run = data[..Math.Min(LongestRun, data.Length)];
            foreach (byte value in run)
            {
                sum += value;
                sumOfSums += sum;
            }

            sum %= Modulus;
            sumOfSums %= Modulus;
            data = data[run.Length..];
        }

        return (sumOfSums << 16) | sum;
    }
}
