using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>Tar files compressed with bzip2 1.0.8, and a writer of xz files. The differential tests compile this file too.</summary>
internal static class CompressedTars
{
    /// <summary>
    /// A tar file of <c>folder/</c>, <c>folder/big</c> (1500 bytes), a hard link, a symbolic link out of the archive, and files
    /// named <c>../../up</c>, <c>/abs/p</c>, <c>C:/drive</c> and an escape sequence with a line feed.
    /// </summary>
    public static byte[] Bzip2 => Convert.FromBase64String("QlpoOTFBWSZTWSMtzsEAAT1/gsmQAAhAAf+QCAAJfHfm30AAAggYMAEMJhJJTExNNGjEAGQBtJkMAaaGjRiMgGgA0MCqKGTU1PUAGRpoNNNADR9/W09uzultuqoQsc0zgcMnCQmYEa6tlaaOGK4NQ6QmDRbrywuZjRCCRHzwvgx4dTWccqXNl/7OyHEIVEgee3dM7t6oj0lGMru2DswiZNsxQac5VwphgMWq1L9+uwvoO4K2yDKWkVm1BbMVFKZCYXUu9e/EPDAbugFzj5xfeoO+LKSynCMrs/E0KigwU2LaAHpp5dU+UCOQB0mGPlkT0PJWTMxtQzkgpBDIYLuSKcKEgRludgg=");

    /// <summary>The same entries without the zeros that end a tar file, in two bzip2 streams cut inside a header.</summary>
    public static byte[] Bzip2InTwoStreams => [.. Convert.FromBase64String("QlpoOTFBWSZTWeBwcGUAAEfbgsiAQAD/gAEgd6SeAAAICAAgAHQSqPU2kaaGQBpk0EpqnqaaaAAADWFFaJwaT8lhSCJKJEZDIgVOMOIAvwcCAwQSBF6iRHgrQxt0LhrhgzQciooTIyOj6s5UKEyhUqVIH4u5IpwoSHA4ODKA"), .. Convert.FromBase64String("QlpoOTFBWSZTWSjnyDUAAAD/gsmQBAhAAf+QCAAJXHfm30AAAgg4MADYUREaBoAADQAGgxDGQyGg0GjQBoAGhgilGQmUBp6noRoD01NDajT1M+f77Y/VEW456xNC65oKEFvw3bCJTzHcOsGFsrsvLh1CMCHKjSFq03m8ZdPpTzjzC4VqGAB4ZRHEkIYwE4KMF7pMQesMxvtgplTSNdUqOPCsZjsBqtRvGUT1DcMxpsGAy8JjlA4GAXix6/fiZqHIlmoyCsMkSVQ3wEcbxYtGgE24AlnEJUAdXbyLYYiDamlKhtFhP8XckU4UJAo58g1A")];

    /// <summary>A tar file of <c>huge</c>, 64 MiB of zeros, and <c>after</c>, in a few hundred bytes.</summary>
    public static byte[] HugeBzip2 => Convert.FromBase64String("QlpoOTFBWSZTWdrUBxgFfj3bgMwAQAB/AAAEYsAeAAAIIABwUaMgaNMjQRRJo1GNQx6pm5SKAKqiWABAVVEx1vsRjbUAQFVRIY9SkwBmS8GdCZ5tzcnQ3vOsGb2POq+9zVVgVAFVRP5igrJMprOLqm2UAUT9twGRAIAA/wAAEMYAPAABEEAA4KADEaaaNBFJMjRGyEP1Tu0gRAgqggJNQVVQQExb3sRe+oqqggJDG9EpAGaBfNdMUOdyxi2uma7VMfjz5EzM3BVUEBP4u5IpwoSDg+nH2A==");

    /// <summary>One xz stream, stored rather than compressed and without an integrity check.</summary>
    /// <param name="blocks">What each block holds, and the code its header gives for the size of its dictionary: 0 is 4 KiB, 28 is 64 MiB, 40 is 4 GiB.</param>
    public static byte[] Xz(params (byte[] Data, byte DictionaryCode)[] blocks)
    {
        List<byte> file = [0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0, .. WithCrc32([0, 0])];
        List<byte> index = [0, .. Number(blocks.Length)];
        foreach ((byte[] data, byte dictionaryCode) in blocks)
        {
            byte[] block = [.. WithCrc32([2, 0, 0x21, 1, dictionaryCode, 0, 0, 0]), .. StoredChunks(data)];
            file.AddRange(InWholeWords(block));
            index.AddRange([.. Number(block.Length), .. Number(data.Length)]);
        }

        byte[] wholeIndex = WithCrc32(InWholeWords([.. index]));
        byte[] indexWords = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(indexWords, (wholeIndex.Length / 4) - 1);
        byte[] footer = [.. indexWords, 0, 0];
        return [.. file, .. wholeIndex, .. Crc32(footer), .. footer, .. "YZ"u8];
    }

    /// <summary>One xz stream of one block with a small dictionary.</summary>
    /// <param name="data">What it holds.</param>
    public static byte[] Xz(byte[] data) => Xz((data, 0));

    // LZMA2 chunks: the first empties the dictionary, and a zero ends them.
    private static IEnumerable<byte> StoredChunks(byte[] data) =>
        [.. data.Chunk(1 << 16).SelectMany((chunk, index) => (byte[])[(byte)(index == 0 ? 1 : 2), (byte)((chunk.Length - 1) >> 8), (byte)(chunk.Length - 1), .. chunk]), 0];

    private static byte[] Number(int value) => value < 0x80 ? [(byte)value] : [(byte)(value | 0x80), .. Number(value >> 7)];

    private static byte[] InWholeWords(byte[] bytes) => [.. bytes, .. new byte[-bytes.Length & 3]];

    private static byte[] WithCrc32(byte[] bytes) => [.. bytes, .. Crc32(bytes)];

    private static byte[] Crc32(byte[] bytes)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) * 0xEDB88320);
            }
        }

        byte[] stored = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(stored, ~crc);
        return stored;
    }
}
