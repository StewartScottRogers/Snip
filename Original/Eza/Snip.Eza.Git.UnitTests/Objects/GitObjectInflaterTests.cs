using System.IO.Compression;

namespace Snip.Eza.Git.Objects;

[TestClass]
public sealed class GitObjectInflaterTests
{
    [TestMethod]
    [DataRow(3L, true)]
    [DataRow(2L, true)]
    [DataRow(4L, false)]
    [DataRow(-1L, false)]
    [DataRow(GitObjectInflater.MaximumLength + 1L, false)]
    public void Inflate_ReadsTheLengthClaimed_OrThrows(long length, bool isRead)
    {
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionMode.Compress, leaveOpen: true))
        {
            zlib.Write([1, 2, 3]);
        }

        compressed.Position = 0;
        if (isRead)
        {
            Assert.HasCount((int)length, GitObjectInflater.Inflate(compressed, length));
        }
        else
        {
            Assert.ThrowsExactly<InvalidDataException>(() => GitObjectInflater.Inflate(compressed, length));
        }
    }
}
