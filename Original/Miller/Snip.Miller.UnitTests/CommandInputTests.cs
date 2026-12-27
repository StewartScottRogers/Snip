namespace Snip.Miller;

/// <summary>The input of a command that may be gone, over a fake pipe with room for 65,536 bytes and a clock the test moves.</summary>
[TestClass]
public sealed class CommandInputTests
{
    private const int Room = 65_536;

    private readonly ManualTimerClock clock = new();
    private readonly List<string> events = [];
    private readonly FakePipe pipe;
    private readonly CommandInput input;

    public CommandInputTests()
    {
        this.pipe = new FakePipe(this.events);
        this.input = new CommandInput(this.pipe, new ReadEnd(this.pipe), "broken pipe", this.clock, () => this.events.Add("waited"), () => this.pipe.IsWaiting);
    }

    [TestMethod]
    public void Write_CommandHasGoneAndThePipeHasRoom_IsQuiet()
    {
        this.input.Write(new byte[Room]);
        this.input.Dispose();

        Assert.AreEqual(Room, this.pipe.Written);
    }

    [TestMethod]
    public void Write_CommandHasGoneAndThePipeIsFull_FailsAsMlrOnceItHasWaited()
    {
        this.pipe.WhenFull = this.clock.GoOff;
        this.input.Write(new byte[Room]);

        IOException exception = Assert.ThrowsExactly<IOException>(() => this.input.Write([1], 0, 1));

        Assert.AreEqual("write |1: broken pipe", exception.Message);
        Assert.IsNull(this.clock.DueTime);
    }

    /// <summary>A busy computer: each write is made more than a second late, with room for all of it and nobody reading (BL-872).</summary>
    [TestMethod]
    public void Write_LateButNotWaitingForRoom_KeepsTheReadEndAndLooksAgain()
    {
        List<TimeSpan?> nextLooks = [];
        this.pipe.WhenWritten = () =>
        {
            this.clock.GoOff();
            nextLooks.Add(this.clock.DueTime);
        };

        this.input.Write(new byte[Room / 2]);
        this.input.Write(new byte[Room / 2]);

        Assert.AreEqual(Room, this.pipe.Written);
        Assert.IsTrue(this.pipe.ReadEndIsOpen);
        Assert.AreSequenceEqual(new TimeSpan?[] { CommandInput.LongestWait, CommandInput.LongestWait }, nextLooks);
        Assert.IsNull(this.clock.DueTime);
    }

    /// <summary>The timer may have gone off just as the write returned: the pipe is not asked then, which may be closed by now.</summary>
    [TestMethod]
    public void Write_TimerRunsAfterTheWriteReturned_DoesNothing()
    {
        this.input.Write(new byte[Room]);
        this.clock.GoOffLate();

        Assert.IsTrue(this.pipe.ReadEndIsOpen);
        Assert.IsNull(this.clock.DueTime);
    }

    [TestMethod]
    public void Write_CommandReadsSlowly_GoesOnAfterTheWait()
    {
        this.pipe.HasReader = true;
        this.pipe.WhenFull = this.clock.GoOff;

        this.input.Write(new byte[Room]);
        this.input.Write(new byte[Room]);

        Assert.AreEqual(2 * Room, this.pipe.Written);
    }

    /// <summary>What every pipe has room for never waits, so a slow computer cannot make it fail.</summary>
    [TestMethod]
    [DataRow(CommandInput.SmallestPipe, false)]
    [DataRow(CommandInput.SmallestPipe + 1, true)]
    public void Write_TimesOnlyAWriteThatMayWait(int count, bool isTimed)
    {
        TimeSpan? dueTime = null;
        this.pipe.WhenWritten = () => dueTime = this.clock.DueTime;

        this.input.Write(new byte[count]);

        Assert.AreEqual(isTimed ? CommandInput.LongestWait : null, dueTime);
        Assert.IsNull(this.clock.DueTime);
    }

    [TestMethod]
    public void Dispose_Twice_ClosesTheInputAndThenWaitsOnce()
    {
        this.input.Write(new byte[CommandInput.SmallestPipe + 1]);
        this.input.Flush();
        this.input.Dispose();
        this.input.Dispose();

        Assert.AreSequenceEqual(["input closed", "read end closed", "waited"], this.events);
        Assert.IsTrue(this.clock.TimerIsDisposed);
    }

    [TestMethod]
    public void Dispose_NothingWasTimed_ClosesTheInput()
    {
        this.input.Dispose();

        Assert.AreSequenceEqual(["input closed", "read end closed", "waited"], this.events);
    }

    [TestMethod]
    public void OnlyWriting_IsSupported()
    {
        Assert.AreEqual((false, false, true), (this.input.CanRead, this.input.CanSeek, this.input.CanWrite));
        Assert.ThrowsExactly<NotSupportedException>(() => _ = this.input.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = this.input.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => this.input.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = this.input.Read([], 0, 0));
        Assert.ThrowsExactly<NotSupportedException>(() => this.input.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => this.input.SetLength(0));
    }

    /// <summary>A pipe that fails when it is full and nobody has its read end open.</summary>
    private sealed class FakePipe(List<string> events) : MemoryStream
    {
        public long Written { get; private set; }

        /// <summary>Gets a value indicating whether a write waits for room: not while it is only late.</summary>
        public bool IsWaiting { get; private set; }

        public bool HasReader { get; set; }

        public bool ReadEndIsOpen { get; set; } = true;

        public Action WhenFull { get; set; } = () => Assert.Fail("The pipe is full.");

        public Action WhenWritten { get; set; } = () => { };

        public List<string> Events => events;

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            this.WhenWritten();
            if (this.Written + buffer.Length > Room)
            {
                this.IsWaiting = true;
                this.WhenFull();
                this.IsWaiting = false;
                if (!this.HasReader && !this.ReadEndIsOpen)
                {
                    throw new IOException("Broken pipe");
                }
            }

            this.Written += buffer.Length;
        }

        protected override void Dispose(bool disposing)
        {
            events.Add("input closed");
            base.Dispose(disposing);
        }
    }

    private sealed class ReadEnd(FakePipe pipe) : IDisposable
    {
        public void Dispose()
        {
            pipe.ReadEndIsOpen = false;
            pipe.Events.Add("read end closed");
        }
    }
}
