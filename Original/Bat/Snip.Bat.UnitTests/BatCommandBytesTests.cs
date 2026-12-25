namespace Snip.Bat;

/// <summary>Content that is not UTF-8, measured on 2026-12-24 with the pinned bat 0.27.0 (Windows x64): undecorated, its bytes come out as they are.</summary>
public sealed partial class BatCommandTests
{
    private static readonly byte[] Latin1 = [0x78, 0xFF, 0xFE, 0x0A, 0x79, 0xE9, 0x0A];

    [TestMethod]
    [DataRow("78FFFE0A79E90A", DisplayName = "Latin-1")]
    [DataRow("78E9", DisplayName = "no last line feed")]
    [DataRow("610062FF0D000A800A", DisplayName = "NUL")]
    [DataRow("610D62E90D630D0A0D0AE90D", DisplayName = "lone CR")]
    [DataRow("EFBBBF626F6DE90A", DisplayName = "UTF-8 byte order mark")]
    [DataRow("FFFE61000A00E9000A000A0A0A00", DisplayName = "UTF-16 little endian")]
    [DataRow("FFFE61000A0062", DisplayName = "UTF-16 cut short")]
    [DataRow("FEFF0061000A00E90A00000A", DisplayName = "UTF-16 big endian")]
    [DataRow("FFFE0000610000000A000000", DisplayName = "UTF-32")]
    [DataRow("EDA080F8880A", DisplayName = "surrogate and overlong bytes")]
    public void Run_ContentThatIsNotUtf8_WritesTheBytesOfAFileAndOfStandardInputUnchanged(string content)
    {
        byte[] bytes = Convert.FromHexString(content);
        BatTestSystem system = new();
        system.Files["bytes"] = bytes;

        AssertBytes(bytes, system.RunOverBytes([], "bytes"));
        AssertBytes(bytes, system.RunOverBytes(bytes));
    }

    [TestMethod]
    public void Run_EveryByteOverManyReads_WritesThemUnchanged()
    {
        byte[] bytes = [.. Enumerable.Range(0, 300_001).Select(index => (byte)(index * 7 % 256))];

        AssertBytes(bytes, new BatTestSystem().RunOverBytes(bytes));
    }

    [TestMethod]
    public void Run_InputsThatAreUtf8AndNot_WritesThemInOrder()
    {
        BatTestSystem system = new();
        system.Files["utf8"] = "é€\n"u8.ToArray();
        system.Files["latin1"] = Latin1;
        system.Files["half"] = [0x63, 0xC3];
        system.Files["rest"] = [0xA9, 0x0A];

        AssertBytes([.. "é€\n"u8, .. Latin1, 0x63, 0xC3, 0xA9, 0x0A, .. Latin1], system.RunOverBytes(Latin1, "utf8", "-", "half", "rest", "latin1"));
    }

    [TestMethod]
    [DataRow("-r 1:1", "FFFE61000A00")]
    [DataRow("-r 2:", "E9000A000A0A0A00")]
    [DataRow("-s", "FFFE61000A00E9000A000A0A0A00")]
    public void Run_LinesOfUtf16FromStandardInput_AreChosenByTheirOwnLineFeeds(string arguments, string expected) =>
        AssertBytes(Convert.FromHexString(expected), new BatTestSystem().RunOverBytes(Convert.FromHexString("FFFE61000A00E9000A000A0A0A00"), arguments.Split(' ')));

    [TestMethod]
    public void Run_NumbersOverContentThatIsNotUtf8_ShowsReplacementCharacters() =>
        AssertBytes("   1 x\uFFFD\uFFFD\n   2 y\uFFFD\n"u8.ToArray(), new BatTestSystem().RunOverBytes(Latin1, "-n"));

    [TestMethod]
    public void Run_TerminalTitleBeforeContentThatIsNotUtf8_WritesTheTitleFirst()
    {
        BatTestSystem system = new();
        system.Variables["PAGER"] = string.Empty;

        AssertBytes([.. "\u001b]0;bat: STDIN\a"u8, .. Latin1], system.RunOverBytes(Latin1, "--paging=always", "--set-terminal-title"));
    }

    /// <summary>The .NET API and the MCP server give writers that hold text and no bytes (ADR-0426).</summary>
    [TestMethod]
    public void Run_ContentThatIsNotUtf8ToAWriterWithoutAStream_WritesReplacementCharacters()
    {
        BatTestSystem system = new();
        system.Files["latin1"] = Latin1;

        Assert.AreEqual(new BatRunResult(0, "x\uFFFD\uFFFD\ny\uFFFD\n", string.Empty), system.Run("latin1"));
    }

    private static void AssertBytes(byte[] expected, (int ExitCode, byte[] Output) run)
    {
        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual(Convert.ToHexString(expected), Convert.ToHexString(run.Output));
    }
}
