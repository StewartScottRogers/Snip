using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins StylePrinter to bat 0.27.0's measured output (--decorations=always --color=never).</summary>
[TestClass]
public sealed class StylePrinterTests
{
    private const StyleComponent Full = StyleComponentResolver.FullComponents;
    private const StyleComponent Default = StyleComponentResolver.DefaultComponents;
    private static readonly InputDescription ATxt = File("a.txt", 4, ContentKind.Text);
    private const string LongLine = "abcdefghijklmnopqrstuvwxyz0123456789 the quick brown fox jumps over\n";

    [TestMethod]
    public void WriteHeader_DefaultStyle_DrawsGridHeaderAndNumbers()
    {
        string output = Render(Settings(Default, 30), ATxt, true, "a\n", "b\n");

        Assert.AreEqual(
            "─────┬────────────────────────\n     │ File: a.txt\n─────┼────────────────────────\n   1 │ a\n   2 │ b\n─────┴────────────────────────\n",
            output);
    }

    [TestMethod]
    public void WriteHeader_FullStyle_AddsSizeLine()
    {
        string output = Render(Settings(Full, 30), ATxt, true, "a\n", "b\n");

        Assert.AreEqual(
            "─────┬────────────────────────\n     │ File: a.txt\n     │ Size: 4 B\n─────┼────────────────────────\n   1 │ a\n   2 │ b\n─────┴────────────────────────\n",
            output);
    }

    [TestMethod]
    [DataRow(StyleComponent.LineNumbers | StyleComponent.HeaderFilename, true, "     File: a.txt\n   1 a\n   2 b\n")]
    [DataRow(StyleComponent.None, true, "a\nb\n")]
    [DataRow(StyleComponent.HeaderFilename, true, "File: a.txt\na\nb\n")]
    [DataRow(StyleComponent.HeaderFilename, false, "\nFile: a.txt\na\nb\n")]
    [DataRow(StyleComponent.HeaderFilesize, true, "Size: 4 B\na\nb\n")]
    [DataRow(StyleComponent.Grid, false, "──────────────────────────────\na\nb\n──────────────────────────────\n")]
    [DataRow(StyleComponent.Rule, true, "a\nb\n")]
    [DataRow(StyleComponent.Rule, false, "──────────────────────────────\na\nb\n")]
    [DataRow(StyleComponent.Rule | StyleComponent.HeaderFilename, false, "──────────────────────────────\nFile: a.txt\na\nb\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.HeaderFilename, true, "──────────────────────────────\nFile: a.txt\n──────────────────────────────\na\nb\n──────────────────────────────\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.LineNumbers, true, "─────┬────────────────────────\n   1 │ a\n   2 │ b\n─────┴────────────────────────\n")]
    [DataRow(StyleComponent.Changes | StyleComponent.LineNumbers, true, "   1 a\n   2 b\n")]
    public void WriteHeader_EachComponent_MatchesBat(StyleComponent components, bool isFirstInput, string expected)
    {
        string output = Render(Settings(components, 30), ATxt, isFirstInput, "a\n", "b\n");

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void WriteHeader_BinaryWithFullStyle_MarksBinaryAndShowsNoContent()
    {
        string output = Render(Settings(Full, 30), File("b.bin", 3, ContentKind.Binary), true, "x\0y");

        Assert.AreEqual("─────┬────────────────────────\n     │ File: b.bin   <BINARY>\n     │ Size: 3 B\n─────┴────────────────────────\n", output);
    }

    [TestMethod]
    public void WriteHeader_BinaryWithHeaderAndNonprintable_FramesContent()
    {
        StyleSettings settings = new(Full, 20, WrappingMode.Character, true);

        string output = Render(settings, File("b.bin", 3, ContentKind.Binary), true, "x␀y");

        Assert.AreEqual("─────┬──────────────\n     │ File: b.bin  \n     │  <BINARY>\n     │ Size: 3 B\n─────┼──────────────\n   1 │ x␀y\n─────┴──────────────\n", output);
    }

    [TestMethod]
    public void WriteHeader_BinaryWithoutHeader_WritesBatWarning()
    {
        InputDescription binary = new("File", "b.bin", "file 'b.bin'", 3, ContentKind.Binary);

        string output = Render(Settings(StyleComponent.Grid | StyleComponent.LineNumbers, 20), binary, true, "x\0y");

        Assert.AreEqual("\u001b[33m[bat warning]\u001b[0m: Binary content from file 'b.bin' will not be printed to the terminal (but will be present if the output of 'bat' is piped). You can use 'bat -A' to show the binary file contents.\n", output);
    }

    [TestMethod]
    [DataRow(ContentKind.Empty, "File: e.txt   <EMPTY>")]
    [DataRow(ContentKind.Utf16LittleEndian, "File: e.txt   <UTF-16LE>")]
    [DataRow(ContentKind.Utf16BigEndian, "File: e.txt   <UTF-16BE>")]
    public void WriteHeader_ContentKind_MarksTitle(ContentKind content, string expected)
    {
        string output = Render(Settings(StyleComponent.HeaderFilename, 40), File("e.txt", 0, content), true);

        Assert.AreEqual(expected + "\n", output);
    }

    [TestMethod]
    public void WriteHeader_EmptyInputWithFullStyle_ClosesWithBottomCorner()
    {
        string output = Render(Settings(Full, 30), File("e.txt", 0, ContentKind.Empty), true);

        Assert.AreEqual("─────┬────────────────────────\n     │ File: e.txt   <EMPTY>\n     │ Size: 0 B\n─────┴────────────────────────\n", output);
    }

    [TestMethod]
    public void WriteHeader_EmptyInputWithoutHeader_WritesNothingNotEvenTheRule()
    {
        string output = Render(Settings(StyleComponent.Grid | StyleComponent.Rule | StyleComponent.LineNumbers, 20), File("e.txt", 0, ContentKind.Empty), false);

        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void WriteHeader_StandardInputOfUnknownSize_ShowsTitleAloneAndDash()
    {
        InputDescription stdin = new(null, "STDIN", "STDIN", null, ContentKind.Empty);

        string output = Render(Settings(Full, 20), stdin, true);

        Assert.AreEqual("─────┬──────────────\n     │ STDIN   <EMPT\n     │ Y>\n     │ Size: -\n─────┴──────────────\n", output);
    }

    [TestMethod]
    [DataRow(16, "─────┬──────────\n     │ File: lon\n     │ g.txt\n     │ Size: 74 \n     │ B\n─────┼──────────\n")]
    [DataRow(8, "────────\nFile: lo\nng.txt\nSize: 74\n B\n────────\n")]
    public void WriteHeader_NarrowTerminal_BreaksHeaderByCharacters(int width, string expected)
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(Full, width), File("long.txt", 74, ContentKind.Text), null, DecorationColours.None, output);

        printer.WriteHeader(true);

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void WriteHeader_WideCharactersInName_CountsCharactersNotColumns()
    {
        string output = Render(Settings(Full, 20), File("日本語日本語の名前.txt", 2, ContentKind.Text), true, "a\n");

        Assert.AreEqual("─────┬──────────────\n     │ File: 日本語日本語の\n     │ 名前.txt\n     │ Size: 2 B\n─────┼──────────────\n   1 │ a\n─────┴──────────────\n", output);
    }

    [TestMethod]
    public void WriteHeader_NumbersAndHeaderWithoutGrid_BreaksAtPanelWidth()
    {
        string output = Render(Settings(StyleComponent.HeaderFilename | StyleComponent.LineNumbers, 12), ATxt, false);

        Assert.AreEqual("\n     File: a\n     .txt\n", output);
    }

    [TestMethod]
    [DataRow(StyleComponent.LineNumbers | StyleComponent.Snip, 79, " ...─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ 8< ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.LineNumbers | StyleComponent.Snip, 30, " ... │ ─ ─ ─ ─ ─ 8< ─ ─ ─ ─ ─\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.Snip, 30, "─ ─ ─ ─ ─ ─ ─ 8< ─ ─ ─ ─ ─ ─ ─\n")]
    public void WriteSnip_Panel_DrawsSnipLine(StyleComponent components, int width, string expected)
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(components, width), ATxt, null, DecorationColours.None, output);

        printer.WriteSnip();

        Assert.AreEqual(expected, output.ToString());
    }

    [TestMethod]
    public void WriteLine_RangesWithSnip_MatchesBat()
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(StyleComponent.Grid | StyleComponent.LineNumbers | StyleComponent.Snip, 30), File("s.txt", 9, ContentKind.Text), null, DecorationColours.None, output);

        printer.WriteHeader(true);
        printer.WriteLine(1, StyledLine.Plain("a\n"));
        printer.WriteSnip();
        printer.WriteLine(5, StyledLine.Plain("b   c\n"));
        printer.WriteFooter();

        Assert.AreEqual("─────┬────────────────────────\n   1 │ a\n ... │ ─ ─ ─ ─ ─ 8< ─ ─ ─ ─ ─\n   5 │ b   c\n─────┴────────────────────────\n", output.ToString());
    }

    [TestMethod]
    public void WriteLine_NonblankNumbering_LeavesEmptyLinesUnnumbered()
    {
        NonblankLineNumbers numbers = new();
        StringWriter output = new();
        StylePrinter printer = new(Settings(StyleComponent.LineNumbers, 30), ATxt, null, DecorationColours.None, output);

        foreach (string line in new[] { "a\n", "\n", "   \n", "b   c\n" })
        {
            printer.WriteLine(numbers.Next(line), StyledLine.Plain(line));
        }

        Assert.AreEqual("   1 a\n     \n   2    \n   3 b   c\n", output.ToString());
    }

    [TestMethod]
    [DataRow(StyleComponent.Grid | StyleComponent.LineNumbers, WrappingMode.Character, "   1 │ abcdefghijklmnopqrstuvw\n     │ xyz0123456789 the quick\n     │  brown fox jumps over\n   2 │ short\n")]
    [DataRow(StyleComponent.LineNumbers, WrappingMode.Character, "   1 abcdefghijklmnopqrstuvwxy\n     z0123456789 the quick bro\n     wn fox jumps over\n   2 short\n")]
    [DataRow(StyleComponent.None, WrappingMode.Character, "abcdefghijklmnopqrstuvwxyz0123\n456789 the quick brown fox jum\nps over\nshort\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.LineNumbers, WrappingMode.Never, "   1 │ abcdefghijklmnopqrstuvwxyz0123456789 the quick brown fox jumps over\n   2 │ short\n")]
    [DataRow(StyleComponent.None, WrappingMode.Never, "abcdefghijklmnopqrstuvwxyz0123456789 the quick brown fox jumps over\nshort\n")]
    [DataRow(StyleComponent.Grid | StyleComponent.LineNumbers, WrappingMode.Word, "   1 │ abcdefghijklmnopqrstuvw\n     │ xyz0123456789 the quick\n     │ brown fox jumps over\n   2 │ short\n")]
    public void WriteLine_WrappingAtThirtyColumns_MatchesBat(StyleComponent components, WrappingMode wrapping, string expected)
    {
        string output = RenderLines(new StyleSettings(components, 30, wrapping, false), LongLine, "short\n");

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(WrappingMode.Word, "aa bb cc\ndd ee ff\ngg hh\naaaa  bbbb\ncccc dddd\nabcdefghij\nklmnopqrst\nu vw xy\nab \ncdefghij\nab cd  \nefghijklm\nabcdefghi \n\nxy\n日本語日本\n語\n")]
    [DataRow(WrappingMode.Character, "aa bb cc d\nd ee ff gg\n hh\naaaa  bbbb\n   cccc dd\ndd\nabcdefghij\nklmnopqrst\nu vw xy\nab  cdefgh\nij\nab cd   ef\nghijklm\nabcdefghi \n \nxy 日本語\n日本語\n")]
    public void WriteLine_PlainAtTenColumns_BreaksAsBat(WrappingMode wrapping, string expected)
    {
        string output = RenderLines(
            new StyleSettings(StyleComponent.None, 10, wrapping, false),
            "aa bb cc dd ee ff gg hh\n", "aaaa  bbbb   cccc dddd\n", "abcdefghijklmnopqrstu vw xy\n", "ab  cdefghij\n", "ab cd   efghijklm\n", "abcdefghi  \n", "xy 日本語日本語\n");

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void WriteLine_WordWrapWithNumbers_KeepsWhitespaceThatFits()
    {
        string output = RenderLines(
            new StyleSettings(StyleComponent.LineNumbers, 16, WrappingMode.Word, false),
            "aa bb cc dd ee ff gg hh\n", "aaaa  bbbb   cccc dddd\n", "abcdefghijklmnopqrstu vw xy\n");

        Assert.AreEqual("   1 aa bb cc dd\n     ee ff gg hh\n   2 aaaa  bbbb \n     cccc dddd\n   3 abcdefghijk\n     lmnopqrstu\n     vw xy\n", output);
    }

    [TestMethod]
    public void WriteLine_WideCharacters_WrapByColumns()
    {
        string output = RenderLines(Settings(StyleComponent.LineNumbers, 30), "ab      cd 日本語日本語日本語日本語 xyz\n", "\n");

        Assert.AreEqual("   1 ab      cd 日本語日本語日\n     本語日本語 xyz\n   2 \n", output);
    }

    [TestMethod]
    public void WriteLine_NumberWiderThanFourDigits_WidensItsOwnPanel()
    {
        string output = RenderLines(Settings(StyleComponent.Grid | StyleComponent.LineNumbers, 14), 9999, "abcdefghijklmnopqrstuvwxyz\n", "abcdefghijklmnopqrstuvwxyz\n");

        Assert.AreEqual("9999 │ abcdefg\n     │ hijklmn\n     │ opqrstu\n     │ vwxyz\n10000 │ abcdef\n      │ ghijkl\n      │ mnopqr\n      │ stuvwx\n      │ yz\n", output);
    }

    [TestMethod]
    [DataRow(11, "───────────\nFile: long.\ntxt\n───────────\nabcdefghijk\n")]
    [DataRow(12, "─────┬──────\n     │ File:\n     │  long\n     │ .txt\n─────┼──────\n   1 │ abcde\n     │ fghij\n     │ k\n")]
    public void WriteLine_TerminalTooNarrowForPanel_DropsPanel(int width, string expected)
    {
        string output = Render(Settings(Default, width), File("long.txt", 12, ContentKind.Text), true, "abcdefghijk\n");

        Assert.AreEqual(expected + (width == 11 ? "───────────\n" : "─────┴──────\n"), output);
    }

    [TestMethod]
    [DataRow(WrappingMode.Never, "a\r\n", "a\r\n")]
    [DataRow(WrappingMode.Never, "a", "a")]
    [DataRow(WrappingMode.Character, "a\r\n", "a\n")]
    public void WriteLine_LineTerminator_MatchesBat(WrappingMode wrapping, string line, string expected)
    {
        string output = RenderLines(new StyleSettings(StyleComponent.None, 30, wrapping, false), line);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void WriteLine_ChangeMarkers_FillTheChangesColumn()
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(Default, 20), ATxt, new PlusOnEvenLines(), DecorationColours.None, output);

        printer.WriteHeader(true);
        printer.WriteLine(1, StyledLine.Plain("a\n"));
        printer.WriteLine(2, StyledLine.Plain("abcdefghijklmn\n"));
        printer.WriteFooter();

        Assert.AreEqual("───────┬────────────\n       │ File: a.txt\n───────┼────────────\n   1   │ a\n   2 + │ abcdefghijk\n       │ lmn\n───────┴────────────\n", output.ToString());
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        StyleSettings settings = Settings(Default, 30);

        Assert.ThrowsExactly<ArgumentNullException>(() => new StylePrinter(null!, ATxt, null, DecorationColours.None, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StylePrinter(settings, null!, null, DecorationColours.None, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StylePrinter(settings, ATxt, null, DecorationColours.None, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StylePrinter(settings, ATxt, null, DecorationColours.None, TextWriter.Null).WriteLine(1, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StylePrinter(settings, ATxt, null, null!, TextWriter.Null));
    }

    [TestMethod]
    public void WriteLine_LineOneHundredThousand_ContinuesUnderFiveColumns()
    {
        string output = RenderLines(Settings(StyleComponent.LineNumbers, 16), 100000, "abcdefghijklmnopq\n");

        Assert.AreEqual("100000 abcdefghi\n      jklmnopq\n", output);
    }

    [TestMethod]
    [DataRow("aaaaaaaa\u0001b\n", "aaaaaaaa\u0001\nb\n")]
    [DataRow("aaaaaaaa👨‍👩‍👧bc\n", "aaaaaaaa👨‍👩‍👧\nbc\n")]
    [DataRow("aaaaaaaae\u0301bcd\n", "aaaaaaaae\u0301b\ncd\n")]
    public void WriteLine_CharactersOfSeveralCodePoints_StayWhole(string line, string expected)
    {
        string output = RenderLines(Settings(StyleComponent.None, 10), line);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void WriteHeaderLineSnipAndFooter_InColour_PaintsTheGutterAndTheHeaderValues()
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(Full, 20), ATxt, null, new DecorationColours("38;5;246", true), output);

        printer.WriteHeader(false);
        printer.WriteLine(1, StyledLine.Plain("abcdefghijklmno\n"));
        printer.WriteSnip();
        printer.WriteFooter();

        const string Border = "\u001b[38;5;246m│\u001b[0m ";
        const string HeaderIndent = "     \u001b[38;5;246m│ \u001b[0m";
        Assert.AreEqual(
            Gutter("─────┬──────────────") + "\n"
            + HeaderIndent + "File: \u001b[1ma.t\n" + HeaderIndent + "xt\u001b[0m\n" + HeaderIndent + "Size: \u001b[1m4 B\n" + HeaderIndent + "\u001b[0m\n"
            + Gutter("─────┼──────────────") + "\n"
            + Gutter("   1") + " " + Border + "abcdefghijklm\n" + Gutter("    ") + " " + Border + "no\n"
            + Gutter(" ... │ ─ ─ ─ 8< ─ ─") + "\n"
            + Gutter("─────┴──────────────") + "\n",
            output.ToString());
    }

    [TestMethod]
    public void WriteHeader_GridWithoutAPanelInColour_WritesTheEmptyBordersCodes()
    {
        StringWriter output = new();
        StylePrinter printer = new(Settings(StyleComponent.Grid | StyleComponent.HeaderFilename, 30), ATxt, null, new DecorationColours("38;5;246", true), output);

        printer.WriteHeader(true);

        string rule = Gutter(new string('─', 30)) + "\n";
        Assert.AreEqual(rule + "\u001b[38;5;246m\u001b[0mFile: \u001b[1ma.txt\u001b[0m\n" + rule, output.ToString());
    }

    [TestMethod]
    [DataRow(WrappingMode.Never, "<ab><cd>\n")]
    [DataRow(WrappingMode.Character, "<ab><cd>\n")]
    [DataRow(WrappingMode.Word, "<ab><cd>\n")]
    public void WriteLine_Segments_AreEachPaintedWithoutTheTerminator(WrappingMode wrapping, string expected)
    {
        StyledLine line = new([Painted("ab"), Painted("cd\n")], null);

        Assert.AreEqual(expected, RenderStyled(StyleComponent.None, wrapping, 10, line));
    }

    [TestMethod]
    [DataRow(WrappingMode.Character, "<aaa ><bb >\n<cc>\n")]
    [DataRow(WrappingMode.Word, "<aaa ><bb>\n<cc>\n")]
    public void WriteLine_SegmentsWrapped_BreakOverTheWholeLine(WrappingMode wrapping, string expected)
    {
        StyledLine line = new([Painted("aaa "), Painted("bb cc\n")], null);

        Assert.AreEqual(expected, RenderStyled(StyleComponent.None, wrapping, 7, line));
    }

    [TestMethod]
    [DataRow(WrappingMode.Never)]
    [DataRow(WrappingMode.Word)]
    public void WriteLine_EscapeSequence_IsWrittenAsItIsAndTakesNoColumns(WrappingMode wrapping)
    {
        StyledLine line = new([new LineSegment("\u001b[31m", null), Painted("abcd\n")], null);

        Assert.AreEqual("\u001b[31m<abcd>\n", RenderStyled(StyleComponent.None, wrapping, 4, line));
    }

    [TestMethod]
    [DataRow(WrappingMode.Never, "<abcdef>;\n")]
    [DataRow(WrappingMode.Character, "<abcd>;\n<ef>\n")]
    public void WriteLine_HyperlinkEnd_FollowsUnbrokenTextAndPrecedesEachBreak(WrappingMode wrapping, string expected)
    {
        StyledLine line = new([Painted("abcdef\n") with { HyperlinkEnd = ";" }], null);

        Assert.AreEqual(expected, RenderStyled(StyleComponent.None, wrapping, 4, line));
    }

    [TestMethod]
    [DataRow(WrappingMode.Never, "ab\n", "<ab>[8]\n")]
    [DataRow(WrappingMode.Never, "abcdefghijkl\n", "<abcdefghijkl>[0]\n")]
    [DataRow(WrappingMode.Never, "ab", "<ab>\n")]
    [DataRow(WrappingMode.Character, "ab\n", "<ab>[8]\n")]
    [DataRow(WrappingMode.Character, "abcdefghijkl\n", "<abcdefghij>\n<kl>[8]\n")]
    public void WriteLine_WithPadding_FillsTheWidthAsBat(WrappingMode wrapping, string text, string expected)
    {
        StyledLine line = new([Painted(text)], width => $"[{width}]");

        Assert.AreEqual(expected, RenderStyled(StyleComponent.Snip, wrapping, 10, line));
    }

    [TestMethod]
    public void EndsWithLineFeed_NoSegments_IsFalse()
    {
        Assert.IsFalse(new StyledLine([], null).EndsWithLineFeed);
    }

    private static string Gutter(string text) => "\u001b[38;5;246m" + text + "\u001b[0m";

    private static LineSegment Painted(string text) => new(text, piece => "<" + piece + ">");

    private static string RenderStyled(StyleComponent components, WrappingMode wrapping, int width, StyledLine line)
    {
        StringWriter output = new();
        new StylePrinter(new StyleSettings(components, width, wrapping, false), ATxt, null, DecorationColours.None, output).WriteLine(1, line);
        return output.ToString();
    }


    private static InputDescription File(string name, long size, ContentKind content) => new("File", name, $"file '{name}'", size, content);

    private static StyleSettings Settings(StyleComponent components, int width) => new(components, width, WrappingMode.Character, false);

    private static string Render(StyleSettings settings, InputDescription input, bool isFirstInput, params string[] lines)
    {
        StringWriter output = new();
        StylePrinter printer = new(settings, input, null, DecorationColours.None, output);
        printer.WriteHeader(isFirstInput);
        for (int index = 0; index < lines.Length; index++)
        {
            printer.WriteLine(index + 1, StyledLine.Plain(lines[index]));
        }

        printer.WriteFooter();
        return output.ToString();
    }

    private static string RenderLines(StyleSettings settings, params string[] lines) => RenderLines(settings, 1, lines);

    private static string RenderLines(StyleSettings settings, int firstNumber, params string[] lines)
    {
        StringWriter output = new();
        StylePrinter printer = new(settings, ATxt, null, DecorationColours.None, output);
        for (int index = 0; index < lines.Length; index++)
        {
            printer.WriteLine(firstNumber + index, StyledLine.Plain(lines[index]));
        }

        return output.ToString();
    }

    private sealed class PlusOnEvenLines : ILineChangeMarkers
    {
        public string MarkerFor(int lineNumber) => lineNumber % 2 == 0 ? "+" : " ";
    }
}
