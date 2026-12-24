namespace Snip.Miller;

/// <summary>The words of a write that fails, as mlr 6.24.0 gives them for <c>/dev/full</c>.</summary>
[TestClass]
public sealed class GoWriteErrorStreamTests
{
    [TestMethod]
    [DataRow("write")]
    [DataRow("flush")]
    [DataRow("close")]
    public void Failure_IsWordedAsGo(string failing)
    {
        GoWriteErrorStream stream = new(new FailingFile(failing), "x", exception => "no " + exception.Message);
        Action action = failing switch
        {
            "write" => () => stream.Write([1], 0, 1),
            "flush" => stream.Flush,
            _ => stream.Dispose,
        };

        Assert.AreEqual("write x: no space", Assert.ThrowsExactly<IOException>(action).Message);
    }

    [TestMethod]
    public void Write_ThatSucceeds_ReachesTheFile()
    {
        MemoryStream file = new();

        using (GoWriteErrorStream stream = new(file, "x", _ => string.Empty))
        {
            stream.Write([1, 2, 3], 1, 2);
            stream.Flush();
        }

        Assert.AreSequenceEqual(new byte[] { 2, 3 }, file.ToArray());
        Assert.IsFalse(file.CanWrite);
    }

    [TestMethod]
    public void OnlyWriting_IsSupported()
    {
        using GoWriteErrorStream stream = new(new MemoryStream(), "x", _ => string.Empty);

        Assert.AreEqual((false, false, true), (stream.CanRead, stream.CanSeek, stream.CanWrite));
        Assert.ThrowsExactly<NotSupportedException>(() => _ = stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = stream.Read([], 0, 0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
    }

    private sealed class FailingFile(string failing) : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) => this.FailOn("write");

        public override void Flush() => this.FailOn("flush");

        protected override void Dispose(bool disposing) => this.FailOn("close");

        private void FailOn(string action)
        {
            if (action == failing)
            {
                throw new IOException("space");
            }
        }
    }
}
