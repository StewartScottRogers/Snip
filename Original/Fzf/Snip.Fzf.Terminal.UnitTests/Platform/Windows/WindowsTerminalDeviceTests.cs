using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform.Windows;
using Snip.Fzf.Terminal.UnitTests.Inline;

namespace Snip.Fzf.Terminal.UnitTests.Platform.Windows;

[TestClass]
public sealed class WindowsTerminalDeviceTests
{
    private const ConsoleInputModes ShellInput =
        ConsoleInputModes.Processed | ConsoleInputModes.Line | ConsoleInputModes.Echo | ConsoleInputModes.QuickEdit | ConsoleInputModes.Extended;

    private const ConsoleOutputModes ShellOutput = ConsoleOutputModes.Processed | ConsoleOutputModes.WrapAtEndOfLine;

    private readonly FakeConsole console = new();
    private readonly ManualTimerClock clock = new();

    [TestMethod]
    public void EnterRawMode_SetsVirtualTerminalModesWithoutLineEchoOrSignals()
    {
        using WindowsTerminalDevice device = OpenDevice();

        device.EnterRawMode();

        Assert.AreEqual(0x0280u, (uint)console.Input);
        Assert.AreEqual(0x000Du, (uint)console.Output);
    }

    [TestMethod]
    public void RestoreMode_SetsTheModesTheConsoleHad()
    {
        using WindowsTerminalDevice device = OpenDevice();
        device.EnterRawMode();

        device.RestoreMode();

        Assert.AreEqual(ShellInput, console.Input);
        Assert.AreEqual(ShellOutput, console.Output);
    }

    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public void EnterRawMode_AModeRefused_Throws(bool refusesInput, bool refusesOutput)
    {
        using WindowsTerminalDevice device = OpenDevice();
        console.RefusesInput = refusesInput;
        console.RefusesOutput = refusesOutput;

        Assert.ThrowsExactly<IOException>(device.EnterRawMode);
    }

    [TestMethod]
    public void Read_KeysTyped_AreUtf8AndRepeated()
    {
        using WindowsTerminalDevice device = OpenDevice();
        console.Keys = [Down('é'), new ConsoleKeyRecord(false, 1, 0x41, 'é', false), new ConsoleKeyRecord(true, 3, 0x41, 'a', false)];

        byte[] bytes = device.Read(TimeSpan.FromMilliseconds(50));

        Assert.AreEqual("éaaa", Encoding.UTF8.GetString(bytes));
        Assert.AreEqual(TimeSpan.FromMilliseconds(50), console.LastTimeout);
    }

    [TestMethod]
    public void Read_SurrogatePairSplitAcrossReads_IsOneCharacter()
    {
        using WindowsTerminalDevice device = OpenDevice();

        console.Keys = [Down('\ud83d')];
        byte[] first = device.Read(TimeSpan.Zero);
        console.Keys = [Down('\ude00')];
        byte[] second = device.Read(TimeSpan.Zero);

        Assert.IsEmpty(first);
        Assert.AreSequenceEqual("😀"u8.ToArray(), second);
    }

    [TestMethod]
    public void Read_InRawMode_TurnsVirtualTerminalInputOnAgain()
    {
        using WindowsTerminalDevice device = OpenDevice();
        device.EnterRawMode();
        console.Input = ShellInput;

        device.Read(TimeSpan.Zero);
        ConsoleInputModes afterNoKeys = console.Input;
        console.Keys = [Down('a')];
        device.Read(TimeSpan.Zero);

        Assert.AreEqual(ShellInput, afterNoKeys);
        Assert.AreEqual(WindowsTerminalDevice.RawInput, console.Input);
    }

    [TestMethod]
    public void Read_ModeRestoredMeanwhile_LeavesItRestored()
    {
        using WindowsTerminalDevice device = OpenDevice();
        device.EnterRawMode();
        device.RestoreMode();
        console.Keys = [Down('a')];

        device.Read(TimeSpan.Zero);

        Assert.AreEqual(ShellInput, console.Input);
    }

    [TestMethod]
    public void Write_CharacterSplitAcrossWrites_IsWrittenWhole()
    {
        using WindowsTerminalDevice device = OpenDevice();
        byte[] bytes = Encoding.UTF8.GetBytes("a漢😀");

        device.Write(bytes.AsSpan(0, 2));
        device.Write(bytes.AsSpan(2));

        Assert.AreEqual("a漢😀", console.Written.ToString());
    }

    [TestMethod]
    public void WatchSize_CallsWhenThePollIsDueUntilDisposed()
    {
        using WindowsTerminalDevice device = OpenDevice();
        int calls = 0;

        IDisposable watch = device.WatchSize(() => calls++);
        clock.Advance(WindowsTerminalDevice.SizePollInterval);
        watch.Dispose();
        clock.Advance(WindowsTerminalDevice.SizePollInterval);

        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void ReadSize_IsTheWindows()
    {
        using WindowsTerminalDevice device = OpenDevice();

        Assert.AreEqual(new TerminalSize(120, 30), device.ReadSize());
    }

    [TestMethod]
    public void Dispose_ClosesTheConsole()
    {
        OpenDevice().Dispose();

        Assert.IsTrue(console.IsClosed);
    }

    private static ConsoleKeyRecord Down(char character) => new(true, 1, 0x41, character, false);

    private WindowsTerminalDevice OpenDevice() => new(console, clock);

    private sealed class FakeConsole : IWindowsConsole
    {
        public ConsoleInputModes Input { get; set; } = ShellInput;

        public ConsoleOutputModes Output { get; private set; } = ShellOutput;

        public bool RefusesInput { get; set; }

        public bool RefusesOutput { get; set; }

        public IReadOnlyList<ConsoleKeyRecord> Keys { get; set; } = [];

        public TimeSpan LastTimeout { get; private set; }

        public StringBuilder Written { get; } = new();

        public bool IsClosed { get; private set; }

        public ConsoleInputModes ReadInputMode() => Input;

        public ConsoleOutputModes ReadOutputMode() => Output;

        public bool TrySetInputMode(ConsoleInputModes mode)
        {
            Input = RefusesInput ? Input : mode;
            return !RefusesInput;
        }

        public bool TrySetOutputMode(ConsoleOutputModes mode)
        {
            Output = RefusesOutput ? Output : mode;
            return !RefusesOutput;
        }

        public TerminalSize? ReadWindowSize() => new TerminalSize(120, 30);

        public IReadOnlyList<ConsoleKeyRecord> ReadKeys(TimeSpan timeout)
        {
            LastTimeout = timeout;
            return Keys;
        }

        public void Write(ReadOnlySpan<char> text) => Written.Append(text);

        public void Dispose() => IsClosed = true;
    }
}
