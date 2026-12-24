using System.IO.Pipes;
using Microsoft.Win32.SafeHandles;

namespace Snip.Ignore;

[TestClass]
public sealed class OpenedFileTests
{
    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(200_000, 200_000)]
    [DataRow(200_000, int.MaxValue)]
    public void ReadToEnd_OfAFile_IsItsBytes(int length, int limit)
    {
        byte[] content = [.. Enumerable.Range(0, length).Select(number => (byte)number)];

        CollectionAssert.AreEqual(content, ReadFile(content, limit));
    }

    [TestMethod]
    public void ReadToEnd_OfAFileOverTheLimit_IsAnError() => Assert.ThrowsExactly<IOException>(() => ReadFile(new byte[11], 10));

    [TestMethod]
    public void ReadToEnd_OfAPipe_IsWhatIsWrittenUntilItIsClosed() => CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, ReadPipe([1, 2, 3], 3));

    [TestMethod]
    public void ReadToEnd_OfAPipeOverTheLimit_IsAnError() => Assert.ThrowsExactly<IOException>(() => ReadPipe([1, 2, 3], 2));

    private static byte[] ReadFile(byte[] content, int limit)
    {
        string path = Path.Join(Path.GetTempPath(), "snip-ignore-" + Guid.NewGuid().ToString("N"));
        File.WriteAllBytes(path, content);
        try
        {
            using SafeFileHandle file = File.OpenHandle(path);
            Assert.IsTrue(OpenedFile.IsRegular(file));
            return OpenedFile.ReadToEnd(file, limit);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static byte[] ReadPipe(byte[] content, int limit)
    {
        using AnonymousPipeServerStream writer = new(PipeDirection.Out);
        using AnonymousPipeClientStream reader = new(PipeDirection.In, writer.ClientSafePipeHandle);
        using SafeFileHandle file = new(reader.SafePipeHandle.DangerousGetHandle(), ownsHandle: false);
        writer.Write(content);
        writer.Dispose();
        Assert.IsFalse(OpenedFile.IsRegular(file));
        return OpenedFile.ReadToEnd(file, limit);
    }
}
