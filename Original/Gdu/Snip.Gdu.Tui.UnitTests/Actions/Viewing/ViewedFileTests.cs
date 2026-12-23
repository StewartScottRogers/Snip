using Snip.Gdu.Tui.Actions.Viewing.Compressed;

namespace Snip.Gdu.Tui.Actions.Viewing;

[TestClass]
public sealed class ViewedFileTests
{
    private readonly FakeViewedFiles files = new();

    [TestMethod]
    public void ReadPart_APlainFile_Gives501LinesAtATime()
    {
        files.Add("/f", string.Concat(Enumerable.Range(1, 600).Select(number => $"line {number}\n")));
        using ViewedFile file = new(files, "/f");

        ViewedPart first = file.ReadPart();
        ViewedPart second = file.ReadPart();

        Assert.AreEqual("line 501", first.Lines[^1]);
        Assert.IsFalse(first.IsLast);
        Assert.HasCount(99, second.Lines);
        Assert.IsTrue(second.IsLast);
    }

    [TestMethod]
    public void ReadPart_OneLongLine_IsReadNoFurtherThanAsked()
    {
        files.Add("/f", new byte[20 << 20]);
        using ViewedFile file = new(files, "/f");

        ViewedPart part = file.ReadPart();

        Assert.HasCount(501, part.Lines);
        Assert.IsLessThan(3L << 20, files.Opened[0].BytesRead);
    }

    [TestMethod]
    public void ReadPart_AGzipFileOfAGibibyte_DecompressesOnlyWhatIsAsked()
    {
        using MemoryStream compressed = new();
        byte[] member = CompressedSamples.Gzip(new byte[64 << 20]);
        for (int index = 0; index < 16; index++)
        {
            compressed.Write(member);
        }

        files.Add("/f", compressed.ToArray());
        using ViewedFile file = new(files, "/f");
        long before = GC.GetAllocatedBytesForCurrentThread();

        ViewedPart part = file.ReadPart();

        Assert.HasCount(501, part.Lines);
        Assert.IsLessThan(40L << 20, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.IsLessThan(member.Length * 2L, files.Opened[0].BytesRead);
    }

    [TestMethod]
    public void ReadPart_AFailureAfterAWholePart_ComesWithTheNext()
    {
        files.AddFailing("/f", [.. Enumerable.Repeat((byte)'\n', 501)], new IOException("bad disk"));
        using ViewedFile file = new(files, "/f");

        Assert.IsNull(file.ReadPart().ReadFailure);
        ViewedPart last = file.ReadPart();

        Assert.AreEqual("Error reading file: read /f: bad disk", last.ReadFailure);
        Assert.IsTrue(last.IsLast);
    }

    [TestMethod]
    public void ReadPart_WhatCannotBeOpened_SaysWhy()
    {
        files.AddOpening("/pipe", () => ViewedFileOpening.NotRegular);

        ViewedPart missing = new ViewedFile(files, "/gone").ReadPart();
        ViewedPart pipe = new ViewedFile(files, "/pipe").ReadPart();

        Assert.AreEqual("Error opening file: stat /gone: gone", missing.OpeningFailure);
        Assert.IsFalse(missing.IsNotRegular);
        Assert.IsTrue(pipe.IsNotRegular);
        Assert.IsNull(pipe.OpeningFailure);
    }

    [TestMethod]
    public void ReadPart_ACompressedFileWithoutAHeader_IsClosedAgain()
    {
        files.Add("/f", [0x1F, 0x8B, 8]);

        ViewedPart part = new ViewedFile(files, "/f").ReadPart();

        Assert.AreEqual("Error reading file: error creating gzip reader: unexpected EOF", part.OpeningFailure);
        Assert.IsTrue(files.Opened[0].IsClosed);
    }

    [TestMethod]
    public void Dispose_ClosesTheFileAndEndsReading()
    {
        files.Add("/f", "one\n");
        ViewedFile file = new(files, "/f");
        file.ReadPart();

        file.Dispose();

        Assert.IsTrue(files.Opened[0].IsClosed);
        Assert.AreSame(ViewedPart.Empty, file.ReadPart());
    }

    [TestMethod]
    public void Dispose_BeforeItIsOpen_OpensNothing()
    {
        files.Add("/f", "one\n");
        ViewedFile file = new(files, "/f");

        file.Dispose();

        Assert.IsEmpty(file.ReadPart().Lines);
        Assert.IsEmpty(files.Opened);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Dispose_WhileAFileWithoutTextIsDecompressed_StopsIt()
    {
        // Members that hold nothing, without end: gdu would read them for ever.
        EndlessEmptyMembers endless = new();
        files.AddOpening("/f", () => new ViewedFileOpening(endless, null));
        ViewedFile file = new(files, "/f");
        Task<ViewedPart> reading = Task.Run(file.ReadPart, TestContext.CancellationToken);
        await endless.HasBeenRead.Task.WaitAsync(TestContext.CancellationToken);

        file.Dispose();

        Assert.IsEmpty((await reading).Lines);
        Assert.IsTrue(endless.IsClosed);
    }

    public TestContext TestContext { get; set; } = null!;

    private sealed class EndlessEmptyMembers : MemoryStream
    {
        private static readonly byte[] Member = [0x1F, 0x8B, 8, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0];

        private int next;

        public TaskCompletionSource HasBeenRead { get; } = new();

        public bool IsClosed { get; private set; }

        public override long Position
        {
            get => next;
            set => next = (int)value;
        }

        public override int Read(Span<byte> buffer)
        {
            for (int index = 0; index < buffer.Length; index++)
            {
                buffer[index] = Member[next];
                next = (next + 1) % Member.Length;
            }

            if (buffer.Length > 1000)
            {
                HasBeenRead.TrySetResult();
            }

            return buffer.Length;
        }

        protected override void Dispose(bool disposing) => IsClosed = true;
    }
}
