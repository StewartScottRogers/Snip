using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf;

/// <summary><c>--bench</c>, <c>--threads</c>, <c>--ambidouble</c> and <c>--tty-default</c> through <c>snip fuzzy</c>.</summary>
[TestClass]
public sealed class FzfBenchThreadsWidthTtyRunTests
{
    private static readonly FzfKeyEvent Escape = new(FzfKey.Escape, FzfKeyModifiers.None, default, "\e"u8.ToArray());

    [TestMethod]
    public void Run_FilterWithBench_PrintsTimingsInPlaceOfTheMatches()
    {
        ScriptedFinderSystem machine = new() { Clock = new SteppingClock() };

        (int exitCode, string output, string error) = machine.Run("a\nb\n", "-f", "zz", "--bench=10ms");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        Assert.Contains("  items: 2  matches: 0 (0.00%)  ", output);
    }

    // A clock that moves one millisecond each time it is asked, so that a bench ends.
    private sealed class SteppingClock : TimeProvider
    {
        private long asked;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => ++asked;
    }

    [TestMethod]
    [DataRow("--threads=0")]
    [DataRow("--threads=64")]
    public void Run_FilterWithThreads_PrintsTheMatches(string threads)
    {
        (int exitCode, string output, _) = new ScriptedFinderSystem().Run("b\nab\na\n", "-f", "a", threads);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\nab\n", output);
    }

    [TestMethod]
    [DataRow(null, "/dev/tty")]
    [DataRow("--no-tty-default", "")]
    [DataRow("--tty-default=/dev/pts/9", "/dev/pts/9")]
    public void Run_TheFinder_OpensTheTerminalOfTheTtyOptions(string? option, string device)
    {
        ScriptedFinderSystem machine = new();
        machine.Terminal.Enqueue(Escape);

        machine.Run("a\n", option is null ? ["--sync"] : ["--sync", option]);

        Assert.AreEqual(device, machine.TtyDevices.Distinct().Single());
    }

    [TestMethod]
    public void Run_TheFinderWithAmbidouble_DrawsAmbiguousCharactersTwoColumnsWide()
    {
        Assert.AreNotEqual(Drawn("--no-ambidouble"), Drawn("--ambidouble"));

        // --no-unicode draws the border in ASCII.
        Assert.AreNotEqual(Drawn("--no-unicode"), Drawn("--unicode"));

        static string Drawn(string option)
        {
            ScriptedFinderSystem machine = new();
            machine.Terminal.Enqueue(Escape);
            machine.Run("a\n", "--sync", "--border", option);
            return Convert.ToBase64String(machine.Terminal.WrittenBytes());
        }
    }
}
