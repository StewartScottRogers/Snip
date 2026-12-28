using Snip.TerminalDevices.Unix;

namespace Snip.TerminalDevices.UnitTests.Unix;

[TestClass]
public sealed class UnixTerminalDeviceTests
{
    private readonly FakeStty stty = new();
    private readonly FakeTtyStream tty = new();

    [TestMethod]
    public void EnterRawMode_SetsTheFlagsOfGosMakeRaw()
    {
        using UnixTerminalDevice device = OpenDevice();

        device.EnterRawMode();

        Assert.AreSequenceEqual(
            [
                "-g",
                "-ignbrk -brkint -parmrk -istrip -inlcr -igncr -icrnl -ixon -opost -echo -echonl -icanon -isig -iexten cs8 -parenb min 1 time 0",
            ],
            stty.Runs);
    }

    [TestMethod]
    public void RestoreMode_GivesBackTheSavedSettingsAsOneArgument()
    {
        using UnixTerminalDevice device = OpenDevice();

        device.RestoreMode();

        Assert.AreSequenceEqual(["-g", "500:5:bf:8a3b"], stty.Runs);
    }

    [TestMethod]
    public void Constructor_NoTerminal_ThrowsWhatSttySaidAndOpensNothing()
    {
        stty.Failure = new SttyResult(2, string.Empty, "sh: cannot open /dev/tty\n");
        bool isOpened = false;

        IOException exception = Assert.ThrowsExactly<IOException>(() => new UnixTerminalDevice(
            stty,
            () =>
            {
                isOpened = true;
                return tty;
            },
            _ => tty));

        Assert.AreEqual("stty -g exited with 2: sh: cannot open /dev/tty", exception.Message);
        Assert.IsFalse(isOpened);
    }

    [TestMethod]
    public void EnterRawMode_Refused_Throws()
    {
        using UnixTerminalDevice device = OpenDevice();
        stty.Failure = new SttyResult(1, string.Empty, "refused");

        Assert.ThrowsExactly<IOException>(device.EnterRawMode);
    }

    [TestMethod]
    public void ReadSize_AsksStty()
    {
        using UnixTerminalDevice device = OpenDevice();

        TerminalDeviceSize? size = device.ReadSize();

        Assert.AreEqual(new TerminalDeviceSize(80, 24), size);
        Assert.AreEqual("size", stty.Runs[^1]);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(480)]
    [DataRow(65535)]
    public void ReadSize_TakesTheHeightInPixelsFromTheTerminal(int pixelHeight)
    {
        using UnixTerminalDevice device = OpenDevice();
        tty.PixelHeight = pixelHeight;

        TerminalDeviceSize? size = device.ReadSize();

        Assert.AreEqual(new TerminalDeviceSize(80, 24) { PixelHeight = pixelHeight }, size);
    }

    [TestMethod]
    public void ReadSize_SttyGivesNoSize_IsNull()
    {
        using UnixTerminalDevice device = OpenDevice();
        tty.PixelHeight = 480;
        stty.Failure = new SttyResult(1, string.Empty, "refused");

        Assert.IsNull(device.ReadSize());
    }

    [TestMethod]
    public void Read_NothingInTime_IsEmpty()
    {
        using UnixTerminalDevice device = OpenDevice();
        tty.IsReadable = false;

        byte[] bytes = device.Read(TimeSpan.FromMilliseconds(50));

        Assert.IsEmpty(bytes);
        Assert.AreEqual(TimeSpan.FromMilliseconds(50), tty.LastTimeout);
    }

    [TestMethod]
    public void Read_BytesArrived_ReturnsThem()
    {
        using UnixTerminalDevice device = OpenDevice();
        tty.Input = "\e[A"u8.ToArray();

        Assert.AreSequenceEqual("\e[A"u8.ToArray(), device.Read(TimeSpan.Zero));
    }

    [TestMethod]
    public void Read_HungUp_Throws()
    {
        using UnixTerminalDevice device = OpenDevice();

        Assert.ThrowsExactly<EndOfStreamException>(() => device.Read(TimeSpan.Zero));
    }

    [TestMethod]
    public void Write_WritesToTheTerminal()
    {
        using UnixTerminalDevice device = OpenDevice();

        device.Write("a"u8);

        Assert.AreSequenceEqual("a"u8.ToArray(), tty.Written);
    }

    [TestMethod]
    public void WatchSize_PassesTheCallbackToTheSignal()
    {
        Action? watched = null;
        using UnixTerminalDevice device = new(stty, () => tty, callback =>
        {
            watched = callback;
            return tty;
        });
        int calls = 0;

        IDisposable watch = device.WatchSize(() => calls++);
        watched!();

        Assert.AreSame(tty, watch);
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void Dispose_ClosesTheTerminal()
    {
        OpenDevice().Dispose();

        Assert.IsTrue(tty.IsClosed);
    }

    private UnixTerminalDevice OpenDevice() => new(stty, () => tty, _ => tty);

    private sealed class FakeStty : IStty
    {
        public List<string> Runs { get; } = [];

        public SttyResult? Failure { get; set; }

        public SttyResult Run(params IReadOnlyList<string> arguments)
        {
            Runs.Add(string.Join(' ', arguments));
            string output = arguments[0] switch { "-g" => "500:5:bf:8a3b\n", "size" => "24 80\n", _ => string.Empty };
            return Failure ?? new SttyResult(0, output, string.Empty);
        }
    }

    private sealed class FakeTtyStream : ITtyStream
    {
        public bool IsReadable { get; set; } = true;

        public TimeSpan LastTimeout { get; private set; }

        public byte[] Input { get; set; } = [];

        public List<byte> Written { get; } = [];

        public bool IsClosed { get; private set; }

        public int PixelHeight { get; set; }

        public bool WaitReadable(TimeSpan timeout)
        {
            LastTimeout = timeout;
            return IsReadable;
        }

        public int Read(Span<byte> buffer)
        {
            Input.CopyTo(buffer);
            return Input.Length;
        }

        public int ReadPixelHeight() => PixelHeight;

        public void Write(ReadOnlySpan<byte> bytes) => Written.AddRange(bytes);

        public void Dispose() => IsClosed = true;
    }
}
