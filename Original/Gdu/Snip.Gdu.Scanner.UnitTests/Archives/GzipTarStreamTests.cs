namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class GzipTarStreamTests
{
    private static readonly byte[] Data = [.. Enumerable.Range(0, 3000).Select(index => (byte)(index * index))];

    [TestMethod]
    public void Read_WholeFile_GivesItsDataAndThenNothing()
    {
        using GzipTarStream stream = new(new MemoryStream(ArchiveBytes.Gzip(Data)));

        CollectionAssert.AreEqual(Data, ReadAll(stream));
        Assert.AreEqual(0, stream.Read(new byte[10], 0, 10));
    }

    [TestMethod]
    public void Read_SeveralMembers_GivesTheirDataTogether()
    {
        CollectionAssert.AreEqual((byte[])[.. Data, .. Data], ReadAll([.. ArchiveBytes.Gzip(Data), .. ArchiveBytes.Gzip(Data)]));
    }

    [TestMethod]
    public void Read_FileCutAnywhere_IsRefused()
    {
        byte[] whole = ArchiveBytes.Gzip(Data);

        for (int length = 0; length < whole.Length; length++)
        {
            Exception failure = Assert.Throws<Exception>(() => ReadAll(whole[..length]));

            Assert.IsTrue(failure is UnreadableArchiveException or InvalidDataException, $"cut at {length}: {failure.GetType()}");
        }
    }

    [TestMethod]
    public void Read_SomethingElseAfterTheLastMember_IsRefused()
    {
        Assert.ThrowsExactly<UnreadableArchiveException>(() => ReadAll([.. ArchiveBytes.Gzip(Data), 1, 2, 3]));
        Assert.ThrowsExactly<UnreadableArchiveException>(() => ReadAll([.. ArchiveBytes.Gzip(Data), .. new byte[20]]));
    }

    [TestMethod]
    public void Constructor_NotAGzipFile_IsRefused()
    {
        Assert.ThrowsExactly<UnreadableArchiveException>(() => new GzipTarStream(new MemoryStream(new byte[100])));
        Assert.ThrowsExactly<UnreadableArchiveException>(() => new GzipTarStream(new MemoryStream()));
    }

    [TestMethod]
    public void ForwardReadStream_OnlyReads()
    {
        using GzipTarStream stream = new(new MemoryStream(ArchiveBytes.Gzip(Data)));

        stream.Flush();

        Assert.AreEqual((true, false, false), (stream.CanRead, stream.CanSeek, stream.CanWrite));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([], 0, 0));
    }

    private static byte[] ReadAll(byte[] file)
    {
        using GzipTarStream stream = new(new MemoryStream(file));
        return ReadAll(stream);
    }

    private static byte[] ReadAll(Stream stream)
    {
        using MemoryStream read = new();
        stream.CopyTo(read, 7);
        return read.ToArray();
    }
}
