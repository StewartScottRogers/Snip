using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>What becomes of a path's control characters at a terminal, as rg 16.0.0 was measured at a Linux pseudo-terminal (ADR-0452).</summary>
[TestClass]
public sealed class TerminalPathTests
{
    private const string Raw = "e\u001b[2J\n\t\u007f\u009bz";
    private const string Shown = "e\uFFFD[2J\uFFFD\uFFFD\uFFFD\uFFFDz";

    [TestMethod]
    public void ReplaceControls_EachControlCharacter_IsOneReplacementCharacter()
    {
        foreach (int control in Enumerable.Range(0x01, 0x1F).Concat(Enumerable.Range(0x7F, 0x21)))
        {
            Assert.AreEqual("a\uFFFDb", Replace(Encoding.UTF8.GetBytes($"a{(char)control}b")), $"U+{control:X4}");
        }
    }

    [TestMethod]
    [DataRow(" ~\u00a0\u00ad\u00e9\u200d\u200e\u2028\u2029\u202e\u2066\ue000\ufeff\ufffd\U000e0001\U0001f600")]
    public void ReplaceControls_FormatAndOtherCharacters_Stay(string path) => Assert.AreEqual(path, Replace(Encoding.UTF8.GetBytes(path)));

    [TestMethod]
    [DataRow("80", "EFBFBD")]
    [DataRow("9B", "EFBFBD")]
    [DataRow("9F9F", "EFBFBDEFBFBD")]
    [DataRow("A0", "A0")]
    [DataRow("FF1B", "FFEFBFBD")]
    [DataRow("E2825F", "E2825F")]
    public void ReplaceControls_BytesThatAreNotUtf8_AreReplacedOnlyWhereATerminalMayTakeThemForControls(string path, string expected) =>
        Assert.AreEqual(expected, Convert.ToHexString(TerminalPath.ReplaceControls(Convert.FromHexString(path))));

    [TestMethod]
    [DataRow(OutputMode.Standard, true, false, "PATH\n1:alpha\n")]
    [DataRow(OutputMode.Standard, false, false, "PATH:1:alpha\n")]
    [DataRow(OutputMode.Standard, false, true, "PATH\01:alpha\n")]
    [DataRow(OutputMode.Count, false, false, "PATH:1\n")]
    [DataRow(OutputMode.CountMatches, false, true, "PATH\01\n")]
    [DataRow(OutputMode.FilesWithMatches, false, false, "PATH\n")]
    [DataRow(OutputMode.FilesWithMatches, false, true, "PATH\0")]
    public void Print_PathWithControls_ReplacesThemOnlyAtATerminal(OutputMode mode, bool heading, bool nul, string expected)
    {
        foreach (bool toTerminal in new[] { true, false })
        {
            StandardPrinterOptions options = new() { Mode = mode, WithFilename = true, Heading = heading, LineNumber = true, Null = nul, ToTerminal = toTerminal };

            Assert.AreEqual(expected.Replace("PATH", toTerminal ? Shown : Raw, StringComparison.Ordinal), PrinterFixture.Print(options, PrinterFixture.AlphaInC(Raw)));
        }
    }

    [TestMethod]
    public void Print_FilesWithoutMatch_ReplacesControlsAtATerminal()
    {
        StandardPrinterOptions options = new() { Mode = OutputMode.FilesWithoutMatch, ToTerminal = true };

        Assert.AreEqual(Shown + "\n", PrinterFixture.Print(options, PrinterFixture.File(Raw, 8, default)));
    }

    [TestMethod]
    public void Print_LineAndSeparators_KeepTheirControlsAtATerminal()
    {
        StandardPrinterOptions options = new()
        {
            WithFilename = true,
            Vimgrep = true,
            Column = true,
            ToTerminal = true,
            FieldMatchSeparator = "\u001b"u8.ToArray(),
        };

        Assert.AreEqual("a\uFFFD\u001b1\u001b\u001b[31mx\u009b\n", PrinterFixture.Print(options, PrinterFixture.File("a\u001b", 8, default, PrinterFixture.Line(1, 0, "\u001b[31mx\u009b\n", (0, 1)))));
    }

    // rg puts the separator in first, so one that is a control character is replaced too.
    [TestMethod]
    [DataRow((byte)0x1B, "a\uFFFDb\uFFFD")]
    [DataRow((byte)0x9B, "a\uFFFDb\uFFFD")]
    [DataRow((byte)'+', "a+b\uFFFD")]
    public void Print_PathSeparator_IsPutInBeforeControlsAreReplaced(byte separator, string expected)
    {
        StandardPrinterOptions options = new() { Mode = OutputMode.FilesWithMatches, PathSeparator = separator, ToTerminal = true };

        Assert.AreEqual(expected + "\n", PrinterFixture.Print(options, PrinterFixture.AlphaInC("a/b\u001b")));
    }

    private static string Replace(byte[] path) => Encoding.UTF8.GetString(TerminalPath.ReplaceControls(path));
}
