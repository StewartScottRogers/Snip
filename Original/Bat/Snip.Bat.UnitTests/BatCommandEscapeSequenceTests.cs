namespace Snip.Bat;

/// <summary>Decorated output that keeps the input's escape sequences: the active attributes written again before each
/// stretch of text, measured with the pinned bat 0.27.0 (Windows x64), 2026-12-22.</summary>
public sealed partial class BatCommandTests
{
    private const string Link = "\u001b]8;;http://x.y/\u001b\\";
    private const string LinkEnd = "\u001b]8;;\u001b\\";
    private const string MarkedText = "\u001b[48;2;51;51;51;38;2;248;248;242m";

    [TestMethod]
    [DataRow("\u001b[31mred\u001b[0m\n", "\u001b[31m\u001b[31mred\u001b[0m\n")]
    [DataRow("\u001b[1mx\u001b[31my\n", "\u001b[1m\u001b[1mx\u001b[31m\u001b[31m\u001b[1my\n")]
    [DataRow("\u001b[31ma\nb\u001b[mc\n", "\u001b[31m\u001b[31ma\n\u001b[31mb\u001b[mc\n")]
    [DataRow("a " + Link + "link" + LinkEnd + " b\n", "a " + Link + Link + "link" + LinkEnd + LinkEnd + " b\n")]
    [DataRow(Link + "a\nb\n", Link + Link + "a" + LinkEnd + "\n" + Link + "b" + LinkEnd + "\n")]
    [DataRow("\u001b(0lqk\u001b(B\n", "\u001b(0\u001b(0lqk\u001b(B\u001b(B\n")]
    public void Run_EscapeSequencesKept_WritesTheActiveAttributesBeforeEachText(string content, string expected)
    {
        BatRunResult result = RunOnEscapes(new BatTestSystem(), content, [.. Decorated, "--style=plain"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_HyperlinkWrapped_EndsItBeforeEachBreakOnly()
    {
        BatRunResult result = RunOnEscapes(
            new BatTestSystem(), Link + "one two three four five\n", [.. Decorated, "--style=plain", "--wrap=character", "--terminal-width=20"]);

        Assert.AreEqual(new BatRunResult(0, $"{Link}{Link}one two three four f{LinkEnd}\n{Link}ive\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ColouredEscapeSequences_WritesTheActiveAttributesInsideTheStyle()
    {
        BatRunResult result = RunOnEscapes(Coloured("truecolor"), "\u001b[31mred\u001b[0m\n", ["-f", "--style=plain"]);

        Assert.AreEqual(new BatRunResult(0, $"\u001b[31m{TrueColourText}\u001b[31mred{Reset}\u001b[0m\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_HyperlinkOnAHighlightedLine_EndsItBeforeThePadding()
    {
        BatRunResult result = RunOnEscapes(
            Coloured("truecolor"), Link + "x\n", ["-f", "--style=plain", "--wrap=never", "--terminal-width=4", "-H", "1"]);

        Assert.AreEqual(
            new BatRunResult(0, $"{Link}{MarkedText}{Link}x{Reset}{LinkEnd}\u001b[48;2;51;51;51m   {Reset}\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("\u001b[7mx\nnext\u001b[m end\n", "\u001b[7m\u001b[4m\u001b[7mx\n\u001b[24m\u001b[4m\u001b[7mnext\u001b[m end\n\u001b[24m")]
    [DataRow("a\u001b[24mb\nc\n", "\u001b[4ma\u001b[24mb\n\u001b[24m\u001b[4mc\n\u001b[24m")]
    public void Run_HighlightedLinesInTheAnsiTheme_UnderlineUntilTheInputSwitchesItOff(string content, string expected)
    {
        BatRunResult result = RunOnEscapes(Coloured(null), content, ["-f", "--style=plain", "--theme=ansi", "-H", "1:2"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    private static BatRunResult RunOnEscapes(BatTestSystem system, string content, string[] options)
    {
        system.Files["esc.txt"] = System.Text.Encoding.UTF8.GetBytes(content);
        return system.Run([.. options, "--strip-ansi=never", "esc.txt"]);
    }
}
