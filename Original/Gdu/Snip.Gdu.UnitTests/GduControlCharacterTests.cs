using Snip.Gdu.Report.Devices;

namespace Snip.Gdu;

/// <summary>What a name with control characters does at a terminal: nothing, as it is written as text there, and as gdu writes it anywhere else (ADR-0415).</summary>
[TestClass]
public sealed class GduControlCharacterTests
{
    private const string Raw = "e\u001b[2J\a\n\r\u007f\u009bz";
    private const string Shown = "e\\x1b[2J\\a\\n\\r\\x7f\\u009bz";
    private const string Yellow = "\u001b[33;1m";
    private const string Blue = "\u001b[34;1m";
    private const string End = "\u001b[0;22m";

    // Tab, U+202E, a backslash, and an emoji whose second half looks like a byte that is not UTF-8.
    private const string Harmless = "t\tb\u202Etxt.exe\\x1b\U0001F480";

    [TestMethod]
    [DataRow("        0 B NAME\n", "-npac", "h")]
    [DataRow("        " + Yellow + "0" + End + " B NAME\n", "-npa", "h")]
    [DataRow("      0 B /work/h/NAME\n", "-pac", "-t", "1", "h")]
    [DataRow("   " + Yellow + "0" + End + " B /work/h/NAME\n", "-pa", "-t", "1", "h")]
    [DataRow("      0 B /work/h\n      0 B /work/h/NAME\n", "-npac", "--depth", "1", "h")]
    [DataRow("    512 B NAME\n", "-spac", "NAME")]
    [DataRow(" " + Yellow + "512" + End + " B NAME\n", "-spa", "NAME")]
    public void Run_NameWithControlCharacters_IsTextAtATerminalOnly(string expected, params string[] arguments)
    {
        AssertListsRawAndShown(machine => machine.Disk.AddDirectory("/work/h").AddFile("/work/h/" + Raw, 0).AddDirectory("/work/" + Raw), expected, arguments);
    }

    [TestMethod]
    [DataRow("e     512 B /NAME\n", "-npac", "h")]
    [DataRow("e     " + Yellow + "512" + End + " B " + Blue + "/NAME" + End + "\n", "-npa", "h")]
    public void Run_DirectoryWithControlCharacters_IsPaintedAroundItsText(string expected, params string[] arguments)
    {
        AssertListsRawAndShown(machine => machine.Disk.AddDirectory("/work/h").AddDirectory("/work/h/" + Raw), expected, arguments);
    }

    [TestMethod]
    [DataRow("SIZE B NAME -> to/NAME\n", "-npac", "--show-symlink-target", "h")]
    [DataRow("SIZE B \u001b[36;1mNAME" + End + " -> to/NAME\n", "-npa", "--show-symlink-target", "h")]
    public void Run_LinkWithControlCharacters_ShowsItsNameAndTargetAsText(string expected, params string[] arguments)
    {
        GduTestMachine machine = new() { OutputIsTerminal = true };
        machine.Disk.AddDirectory("/work/h").AddLink("/work/h/" + Raw, "to/" + Raw);

        string output = machine.Run(arguments).Output;

        string afterSize = expected["SIZE B".Length..].Replace("NAME", Shown, StringComparison.Ordinal);
        StringAssert.EndsWith(output, " B" + afterSize);
        Assert.AreEqual(1, output.Count(character => character == '\n'));
    }

    [TestMethod]
    public void Run_HarmlessCharactersAtATerminal_AreUnchanged()
    {
        GduTestMachine machine = new() { OutputIsTerminal = true };
        machine.Disk.AddDirectory("/work/h").AddFile("/work/h/" + Harmless, 0);

        Assert.AreEqual("        0 B " + Harmless + "\n", machine.Run("-npac", "h").Output);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_ShowDisks_ShowsDevicesAndMountPointsAsTextAtATerminalOnly(bool outputIsTerminal)
    {
        MountedDisk[] disks = [new("/dev/\u001b", "/m/" + Raw, new DiskCapacity(1024, 1024))];
        GduTestMachine machine = new() { OutputIsTerminal = outputIsTerminal, MountedDisks = new FixedDisks(disks) };

        string output = machine.Run("-d", "-nc").Output;

        Assert.AreEqual(
            outputIsTerminal
                ? "   Device      Size      Used      Free Used% Mount point\n/dev/\\x1b   1.0 KiB       0 B   1.0 KiB    0% /m/" + Shown + "\n"
                : " Device      Size      Used      Free Used% Mount point\n /dev/\u001b   1.0 KiB       0 B   1.0 KiB    0% /m/" + Raw + "\n",
            output);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void Run_UnreadableDirectory_AsksAboutOutputAndErrorSeparately(bool outputIsTerminal, bool errorIsTerminal)
    {
        GduTestMachine machine = new() { OutputIsTerminal = outputIsTerminal, ErrorIsTerminal = errorIsTerminal };
        machine.Disk.AddDirectory("/work/h").AddDirectory("/work/h/" + Raw).MakeUnreadable("/work/h/" + Raw, "permission denied");

        (int exitCode, string output, string error) = machine.Run("-npac", "h");

        Assert.AreEqual(0, exitCode);
        StringAssert.EndsWith(output, "512 B /" + (outputIsTerminal ? Shown : Raw) + "\n");
        Assert.AreEqual($"gdu: cannot read directory '/work/h/{(errorIsTerminal ? Shown : Raw)}': Permission denied\n", error);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_ErrorNamingAPath_ShowsItAsTextWhenErrorIsATerminal(bool errorIsTerminal)
    {
        GduTestMachine machine = new() { ErrorIsTerminal = errorIsTerminal, OutputIsTerminal = !errorIsTerminal };
        string name = errorIsTerminal ? Shown : Raw;

        (int exitCode, string output, string error) = machine.Run("-npf", Raw);

        Assert.AreEqual((1, string.Empty, $"Error: opening input file: open {name}: no such file or directory\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_ConfigFileErrors_KeepGdusOwnLineFeedsOnly(bool errorIsTerminal)
    {
        GduTestMachine machine = new() { ErrorIsTerminal = errorIsTerminal };
        machine.ConfigFiles.Files["/" + Raw] = "top: x\nno-color: maybe\n";

        string error = machine.Run("--config-file", "/" + Raw, "-np", "t").Error;

        Assert.AreEqual(
            $"gdu: ignoring the config file: /{(errorIsTerminal ? Shown : Raw)}: yaml: unmarshal errors:\n"
                + "  line 1: cannot unmarshal !!str `x` into int\n  line 2: cannot unmarshal !!str `maybe` into bool\n",
            error);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_CompletionOfABadFlag_ShowsItAsTextWhenErrorIsATerminal(bool errorIsTerminal)
    {
        string error = new GduTestMachine { ErrorIsTerminal = errorIsTerminal }.Run("__complete", "--" + Raw + "=").Error;

        StringAssert.StartsWith(error, $"[Debug] [Error] Subcommand 'gdu' does not support flag '{(errorIsTerminal ? Shown : Raw)}'\n");
    }

    private static void AssertListsRawAndShown(Action<GduTestMachine> addFiles, string expected, string[] arguments)
    {
        foreach (bool isTerminal in new[] { true, false })
        {
            if (!isTerminal && expected.Contains(Yellow, StringComparison.Ordinal))
            {
                continue;
            }

            GduTestMachine machine = new() { OutputIsTerminal = isTerminal, ErrorIsTerminal = !isTerminal };
            addFiles(machine);

            (int exitCode, string output, string error) = machine.Run([.. arguments.Select(argument => argument.Replace("NAME", Raw, StringComparison.Ordinal))]);

            Assert.AreEqual((0, string.Empty), (exitCode, error));
            Assert.AreEqual(expected.Replace("NAME", isTerminal ? Shown : Raw, StringComparison.Ordinal), output);
        }
    }

    private sealed class FixedDisks(IReadOnlyList<MountedDisk> disks) : IMountedDiskReader
    {
        public MountedDiskList Read(CancellationToken cancellation) => new(disks, null);

        public IReadOnlyList<string> OtherMountPointsBelow(string mountPoint, IReadOnlyList<MountedDisk> listed, Func<string, ulong?> findDevice) => [];
    }
}
