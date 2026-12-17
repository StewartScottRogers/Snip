using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class ChildProcessInputTests
{
    private static ChildProcessInput Input(FakeChildProcess process) => new(process, "prefix: ");

    [TestMethod]
    public void Finish_AfterTheEnd_DoesNotWaitAgain()
    {
        FakeChildProcess process = new("x"u8.ToArray(), [], 0);
        using ChildProcessInput input = Input(process);

        Assert.AreEqual("x", new StreamReader(input, Encoding.UTF8).ReadToEnd());
        input.Finish();

        Assert.AreEqual(1, process.WaitCount);
        Assert.AreEqual(0, input.Read(new byte[1], 0, 1));
    }

    [TestMethod]
    public void Finish_BeforeTheEndWhenTheProcessFailsSilently_IsNotAnError()
    {
        FakeChildProcess process = new("xyz"u8.ToArray(), [], 141);
        using ChildProcessInput input = Input(process);
        input.ReadByte();

        input.Finish();

        Assert.AreEqual(1, process.WaitCount);
    }

    [TestMethod]
    public void Finish_BeforeTheEndWhenTheProcessFailsWithStandardError_ThrowsWithoutThePrefix()
    {
        FakeChildProcess process = new("xyz"u8.ToArray(), "  broken  "u8.ToArray(), 1);
        using ChildProcessInput input = Input(process);

        ChildProcessFailedException error = Assert.ThrowsExactly<ChildProcessFailedException>(input.Finish);

        string dashes = new('-', 79);
        Assert.AreEqual($"\n{dashes}\nbroken\n{dashes}", error.Message);
    }

    [TestMethod]
    public void Read_EmptyBuffer_ReadsNothing()
    {
        FakeChildProcess process = new("x"u8.ToArray(), [], 0);
        using ChildProcessInput input = Input(process);

        Assert.AreEqual(0, input.Read([], 0, 0));
        Assert.AreEqual(0, process.WaitCount);
    }

    [TestMethod]
    public void Dispose_DisposesTheProcess()
    {
        FakeChildProcess process = new([], [], 0);

        Input(process).Dispose();

        Assert.IsTrue(process.IsDisposed);
    }

    [TestMethod]
    public void StreamMembers_ReadOnlyAndForwardOnly()
    {
        using ChildProcessInput input = Input(new FakeChildProcess([], [], 0));

        Assert.IsTrue(input.CanRead);
        Assert.IsFalse(input.CanSeek);
        Assert.IsFalse(input.CanWrite);
        input.Flush();
        Assert.ThrowsExactly<NotSupportedException>(() => input.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => input.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => input.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => input.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => input.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => input.Write([1], 0, 1));
    }
}
