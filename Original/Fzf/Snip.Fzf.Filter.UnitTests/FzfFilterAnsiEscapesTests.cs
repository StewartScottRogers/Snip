using Snip.Fzf.Options;

namespace Snip.Fzf.Filter;

/// <summary>What <see cref="FzfFilter"/> matches and prints of lines with escape sequences under <c>--ansi</c>, each case measured on fzf 0.76.0.</summary>
[TestClass]
public sealed class FzfFilterAnsiEscapesTests
{
    private static readonly FzfFilterSettings Ansi = new() { Ansi = true };

    [TestMethod]
    [DataRow("b\u001b]8;;é\u0007c", "bc", DisplayName = "a link with a character outside ASCII, ended by BEL")]
    [DataRow("b\u001b]8;;http://x/日😀\u001b\\c\u001b]8;;\u001b\\d", "bcd", DisplayName = "a link with characters outside ASCII, ended by ST")]
    [DataRow("b\u001b]0;é\u0007c", "bc", DisplayName = "a title with a character outside ASCII")]
    [DataRow("b\u001b]8;;x\u0001y\u0007c", "bc", DisplayName = "a link with a control character in it")]
    [DataRow("b\u001b]0;\u0001y\u0007c", "b0;\u0001y\u0007c", DisplayName = "a title that starts with a control character stays")]
    [DataRow("b\u001b]8;;\u001b", "b", DisplayName = "a link's end cut off after its ESC, at the end of the text")]
    [DataRow("b\u001b]8;;é", "b8;;é", DisplayName = "a link without an end loses only its ESC ]")]
    [DataRow("b\u001b\\5mc", "bc", DisplayName = "ESC \\ read as the start of a control sequence")]
    [DataRow("b😀\bc\u001b😀d", "bcd", DisplayName = "a character past U+FFFF, erased or after ESC, goes whole")]
    [DataRow("b\u001b", "b\u001b", DisplayName = "an ESC with nothing after it stays")]
    public async Task RunAsync_Ansi_PrintsTheLineWithoutTheEscapesFzfTakesOut(string line, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(line + "\n", string.Empty, Ansi);

        Assert.AreEqual(expected + "\n", output);
    }

    // ADR-0415: what fzf leaves in a line reaches the output, also where a terminal would obey it.
    [TestMethod]
    [DataRow("a\u009b2Jb", "a\u009b2Jb", DisplayName = "a control sequence started by the C1 control U+009B stays")]
    [DataRow("a\u009d0;t\u009cb", "a\u009d0;t\u009cb", DisplayName = "a title between the C1 controls U+009D and U+009C stays")]
    [DataRow("a\u001b]0;\ab\u0001\rc", "a0;\ab\u0001\rc", DisplayName = "an empty title loses only its ESC ], and controls outside a sequence stay")]
    public async Task RunAsync_Ansi_PrintsTheControlCharactersFzfLeaves(string line, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(line + "\n", string.Empty, Ansi);

        Assert.AreEqual(expected + "\n", output);
    }

    [TestMethod]
    public async Task RunAsync_AnsiAndRead0_PrintsAnEscBeforeALineFeed()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("a\u001b\nb\0", string.Empty, Ansi with { Read0 = true });

        Assert.AreEqual("a\u001b\nb\n", output);
    }

    [TestMethod]
    [DataRow(true, DisplayName = "--accept-nth=2,1")]
    [DataRow(false, DisplayName = "--accept-nth={2}{1}")]
    public async Task RunAsync_AnsiAndAcceptNth_JoinsAnEscAtTheEndOfALineToAnotherFieldAsFzfDoes(bool ranges)
    {
        FzfFilterSettings settings = ranges
            ? Ansi with { AcceptNth = [new FzfFieldRange(2, 2), new FzfFieldRange(1, 1)] }
            : Ansi with { AcceptNthTemplate = FzfFieldTemplate.Parse("{2}{1}") };

        (int _, string output) = await FzfFilterRun.RunAsync("]0;title\a x\u001b\n", string.Empty, settings);

        Assert.AreEqual("x\u001b]0;title\a\n", output);
    }

    [TestMethod]
    [DataRow("^foo", 0)]
    [DataRow("^foobar$", 0)]
    [DataRow("8;;", 1)]
    public async Task RunAsync_AnsiAndALinkWithACharacterOutsideAscii_MatchesOnlyTheTextShown(string query, int expectedExitCode)
    {
        (int exitCode, string _) = await FzfFilterRun.RunAsync("\u001b]8;;é\u0007foo\u001b]8;;\u0007bar\n", query, Ansi);

        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    public async Task RunAsync_AnsiWithNth_MatchesTheFieldsWithoutALinkWithACharacterOutsideAscii()
    {
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(2, 2)] };

        (int exitCode, string _) = await FzfFilterRun.RunAsync("a \u001b]8;;é\u0007foo\u001b]8;;\u0007 \n", "^foo$", settings);

        Assert.AreEqual(0, exitCode);
    }

    // fzf takes "ESC ]8;; ESC" out whole, so of every two links without an end one "]8;;" is left.
    [TestMethod]
    [Timeout(60_000)]
    [DataRow("\u001b]", 0)]
    [DataRow("\u001b]8;;", 2)]
    public async Task RunAsync_AnsiAndMegabytesOfCommandsWithoutAnEnd_TakesTimeInProportionToTheLine(string piece, int leftOfEach)
    {
        const int Pieces = 1_000_000;

        (int _, string output) = await FzfFilterRun.RunAsync(string.Concat(Enumerable.Repeat(piece, Pieces)) + "\n", string.Empty, Ansi);

        Assert.AreEqual((leftOfEach * Pieces) + 1, output.Length);
    }
}
