using Snip.Gdu.Report.Devices;

namespace Snip.Gdu;

/// <summary><c>snip disk</c> with standard output a terminal, each answer as gdu 6.0.0 wrote it to a pseudo-terminal (ADR-0294).</summary>
[TestClass]
public sealed class GduTerminalListingTests
{
    private const string Coloured =
        "    \u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/a\u001b[0;22m\n"
        + "      \u001b[33;1m300\u001b[0;22m B \u001b[34;1m/.h\u001b[0;22m\n"
        + "        \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/c\u001b[0;22m\n";

    private const string WideWithoutEscapes =
        "                  5.9 KiB /a\n"
        + "                    300 B /.h\n"
        + "                      1 B /c\n";

    private const string Plain = "    5.9 KiB /a\n      300 B /.h\n        1 B /c\n";

    private readonly GduTestMachine _machine = new() { OutputIsTerminal = true };

    [TestMethod]
    [DataRow(Coloured, "-npa", "t")]
    [DataRow(Coloured, "-npa", "--no-color=false", "t")]
    [DataRow(
        "    \u001b[33;1m5.9\u001b[0;22m KiB           \u001b[31;1m3\u001b[0;22m \u001b[34;1m/a\u001b[0;22m\n"
        + "      \u001b[33;1m300\u001b[0;22m B           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/.h\u001b[0;22m\n"
        + "        \u001b[33;1m1\u001b[0;22m B           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/c\u001b[0;22m\n",
        "-npaC",
        "t")]
    [DataRow("\u001b[33;1m6.2\u001b[0;22m KiB t\n", "-spa", "t")]
    [DataRow("\u001b[33;1m4.9\u001b[0;22m KiB /work/t/a/b/two.json\n\u001b[33;1m1000\u001b[0;22m B /work/t/a/one.txt\n", "-t2", "-pa", "t")]
    [DataRow(
        "\u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/work/t/a\u001b[0;22m\n"
        + "\u001b[33;1m4.9\u001b[0;22m KiB \u001b[34;1m/work/t/a/b\u001b[0;22m\n"
        + "\u001b[33;1m1000\u001b[0;22m B /work/t/a/one.txt\n",
        "-npa",
        "--depth",
        "1",
        "t/a")]
    [DataRow("\u001b[33;1m1000\u001b[0;22m B one.txt\n", "-npa", "t/a/one.txt")]
    public void Run_AtATerminal_PrintsGdusColouredListing(string expected, params string[] arguments)
    {
        AssertPrints(expected, arguments);
        Assert.AreEqual(1, _machine.ConsoleEscapesEnabled);
    }

    [TestMethod]
    [DataRow("NO_COLOR", "1", WideWithoutEscapes)]
    [DataRow("TERM", "dumb", WideWithoutEscapes)]
    [DataRow("NO_COLOR", "", Coloured)]
    [DataRow("TERM", "xterm-256color", Coloured)]
    public void Run_ColourVariablesAtATerminal_ChooseEscapesButKeepTheWideColumns(string variable, string value, string expected)
    {
        _machine.Variables[variable] = value;

        AssertPrints(expected, "-npa", "t");
        Assert.AreEqual(expected == Coloured ? 1 : 0, _machine.ConsoleEscapesEnabled);
    }

    [TestMethod]
    [DataRow("-npac")]
    [DataRow("-npa", "--no-color")]
    public void Run_NoColorOptionAtATerminal_PrintsThePlainListing(params string[] arguments)
    {
        AssertPrints(Plain, [.. arguments, "t"]);
        Assert.AreEqual(0, _machine.ConsoleEscapesEnabled);
    }

    /// <summary>The colours under <c>style:</c> are the terminal UI's; only <c>no-color</c> changes the listing, and the flag overrides it.</summary>
    [TestMethod]
    [DataRow("no-color: true\n", Plain)]
    [DataRow("no-color: true\n", Coloured, "--no-color=false")]
    [DataRow("style:\n  result-row:\n    number-color: \"#00ff00\"\n    directory-color: green\n", Coloured)]
    public void Run_ConfigFileAtATerminal_OnlyNoColorChangesTheListing(string config, string expected, params string[] arguments)
    {
        _machine.ConfigFiles.Files["/c.yaml"] = config;

        AssertPrints(expected, ["--config-file", "/c.yaml", "-npa", .. arguments, "t"]);
    }

    /// <summary>gdu writes a name as it is, so what a file is called reaches the terminal (ADR-0294).</summary>
    [TestMethod]
    [DataRow("esc\u001b[31mred\u001b]0;title\u0007")]
    [DataRow("line\nbreak")]
    [DataRow("bidi\u202Etxt.exe")]
    public void Run_NameWithControlCharactersAtATerminal_IsWrittenUnchangedAsGduDoes(string name)
    {
        _machine.Disk.AddDirectory("/work/h").AddFile("/work/h/" + name, 0);

        AssertPrints("        \u001b[33;1m0\u001b[0;22m B " + name + "\n", "-npa", "h");
    }

    [TestMethod]
    [DataRow("/dev/x \u001b[33;1m100.0\u001b[0;22m KiB \u001b[33;1m100.0\u001b[0;22m KiB    \u001b[33;1m0\u001b[0;22m B \u001b[31;1m100%\u001b[0;22m /m\n", "-d", "-n")]
    [DataRow("/dev/x 100.0 KiB 100.0 KiB       0 B  100% /m\n", "-d", "-nc")]
    public void Run_ShowDisksAtATerminal_IsColouredUnlessToldNot(string row, params string[] arguments)
    {
        GduTestMachine machine = new()
        {
            OutputIsTerminal = true,
            MountedDisks = new LinuxMountedDiskReader(
                _ => "338 457 0:51 / /m rw - tmpfs /dev/x rw\n", _ => new DiskCapacityReading(new DiskCapacity(102400, 0), null)),
        };

        Assert.AreEqual(" Device      Size      Used      Free Used% Mount point\n " + row, machine.Run(arguments).Output);
    }

    private void AssertPrints(string expected, params string[] arguments)
    {
        (int exitCode, string output, string error) = _machine.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }
}
