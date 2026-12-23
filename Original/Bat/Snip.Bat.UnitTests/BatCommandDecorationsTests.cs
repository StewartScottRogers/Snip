namespace Snip.Bat;

/// <summary>Bat.md's "Decorations" table (<c>--decorations=always --color=never</c>), row by row, and the layouts
/// measured beside it.</summary>
public sealed partial class BatCommandTests
{
    private static readonly string[] Decorated = ["--decorations=always", "--color=never"];

    [TestMethod]
    public void Run_DefaultStyle_DrawsTheGridHeaderAndNumbersToTheWidth()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "a.txt"]);

        string expected = BatRunResult.GridLine(5, '┬', 30) + "     │ File: a.txt\n" + BatRunResult.GridLine(5, '┼', 30)
            + "   1 │ a\n   2 │ b\n" + BatRunResult.GridLine(5, '┴', 30);
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow(true, 79)]
    [DataRow(false, 80)]
    public void Run_DefaultStyleWithoutAWidth_LaysOutToTheWidthBatHasWithoutAConsole(bool windows, int width)
    {
        BatRunResult result = new BatTestSystem { Windows = windows }.Run([.. Decorated, "a.txt"]);

        StringAssert.StartsWith(result.Output, BatRunResult.GridLine(5, '┬', width));
    }

    [TestMethod]
    public void Run_NumbersAndHeader_IndentsTheHeaderPastTheNumbers()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers,header", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "     File: a.txt\n   1 a\n   2 b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_PlainStyle_WritesTheLinesAsTheyAre()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "a.txt"]);
        BatRunResult unterminated = new BatTestSystem().Run([.. Decorated, "--style=plain", "q.txt"]);

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
        Assert.AreEqual(new BatRunResult(0, "q", string.Empty), unterminated);
    }

    [TestMethod]
    public void Run_NumbersOnAnUnterminatedLine_EndsTheLine()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "q.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 q\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_HeaderOnTwoFiles_PutsABlankLineBetweenThem()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "a.txt", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "File: a.txt\na\nb\n\nFile: a.txt\na\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_HeaderOnABinaryFile_MarksItAndPrintsNoContent()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "b.bin"]);

        Assert.AreEqual(new BatRunResult(0, "File: b.bin   <BINARY>\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_BinaryFileWithoutAHeader_WarnsOnStandardOutput()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "b.bin"]);

        Assert.AreEqual(
            new BatRunResult(0, BatRunResult.WarningPrefix + "Binary content from file 'b.bin' will not be printed to the terminal (but will be present if the output of 'bat' is piped). You can use 'bat -A' to show the binary file contents.\n", string.Empty),
            result);
    }

    [TestMethod]
    public void Run_BinaryAsText_PrintsTheContentUnderItsHeader()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header,numbers", "--binary=as-text", "b.bin"]);

        Assert.AreEqual(new BatRunResult(0, "     File: b.bin   <BINARY>\n   1 x\0y\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_PlainStyleWithTabs_ExpandsTabsToTheTabWidth()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "--tabs=2", "s.txt"]);

        Assert.AreEqual(new BatRunResult(0, "a\n\n\n\nb c\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_NumberWithLineRanges_NumbersTheLinesAsInTheFile()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "-n", "-r", "1:1", "-r", "5", "s.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   5 b   c\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_SnipBetweenRanges_DrawsTheSnipLine()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "--style=snip,numbers", "-r", "1", "-r", "5", "s.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 a\n ...─ ─ ─ ─ ─ ─ 8< ─ ─ ─ ─ ─ ─\n   5 b   c\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_BatStyleVariable_ChoosesTheComponents()
    {
        BatTestSystem system = new();
        system.Variables["BAT_STYLE"] = "numbers";

        BatRunResult result = system.Run([.. Decorated, "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   2 b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_EmptyFile_MarksItEmptyInTheHeader()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "e.txt"]);

        Assert.AreEqual(new BatRunResult(0, BatRunResult.GridLine(5, '┬', 30) + "     │ File: e.txt   <EMPTY>\n" + BatRunResult.GridLine(5, '┴', 30), string.Empty), result);
    }

    [TestMethod]
    public void Run_QuietEmpty_PrintsNothingForAnEmptyFile()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "-E", "e.txt", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "\nFile: a.txt\na\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_FullStyle_AddsTheSize()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "--style=full", "a.txt"]);

        StringAssert.Contains(result.Output, "     │ File: a.txt\n     │ Size: 4 B\n");
    }

    [TestMethod]
    public void Run_RuleStyle_DrawsARuleBetweenFiles()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "--style=rule", "a.txt", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "a\nb\n" + BatRunResult.Rule(30) + "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_RuleWithGrid_WarnsThatTheRuleIsHidden()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--terminal-width=30", "--style=rule,grid", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, BatRunResult.Rule(30) + "a\nb\n" + BatRunResult.Rule(30), BatRunResult.WarningPrefix + "Style 'rule' is a subset of style 'grid', 'rule' will not be visible.\n"), result);
    }

    [TestMethod]
    [DataRow("--wrap=character", "   1 one two three f\n     our five six se\n     ven\n")]
    [DataRow("--wrap=word", "   1 one two three\n     four five six\n     seven\n")]
    public void Run_NarrowWidth_WrapsLongLines(string wrap, string expected)
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "--terminal-width=20", wrap, "long.txt"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow("--terminal-width=20")]
    [DataRow("--terminal-width=-60")]
    public void Run_GivenWidthOrOffset_WrapsByCharacter(string width)
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", width, "long.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 one two three f\n     our five six se\n     ven\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--terminal-width=-100")]
    [DataRow("-S")]
    [DataRow("--wrap=never")]
    public void Run_OffsetPastTheWidthOrChopping_WritesTheLineWhole(string option)
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "--terminal-width=20", option, "long.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 one two three four five six seven\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_NoWidthGiven_DoesNotWrap()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "long.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 one two three four five six seven\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_NumberNonblank_LeavesEmptyLinesUnnumbered()
    {
        BatRunResult result = new BatTestSystem().Run("-b", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 a\n     \n     \n     \n   2 b   c\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_SqueezeBlankDecorated_CountsOnlyLinesInRange()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "-s", "--style=numbers", "s.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   2 \n   5 b   c\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ShowAllDecorated_FramesBinaryContent()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "-A", "--style=header", "b.bin"]);

        Assert.AreEqual(new BatRunResult(0, "File: b.bin   <BINARY>\nx␀y\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_StandardInputDecorated_IsTitledStdinOrByItsFileName()
    {
        BatRunResult unnamed = new BatTestSystem { StandardInput = "q\n" }.Run([.. Decorated, "--style=header", "-"]);
        BatRunResult named = new BatTestSystem { StandardInput = "q\n" }.Run([.. Decorated, "--style=header", "--file-name=x.rs"]);
        BatRunResult empty = new BatTestSystem().Run([.. Decorated, "--style=header"]);

        Assert.AreEqual(new BatRunResult(0, "STDIN\nq\n", string.Empty), unnamed);
        Assert.AreEqual(new BatRunResult(0, "File: x.rs\nq\n", string.Empty), named);
        Assert.AreEqual(new BatRunResult(0, "STDIN   <EMPTY>\n", string.Empty), empty);
    }

    [TestMethod]
    public void Run_ChangesStyleOnAChangedFile_DrawsTheChangeMarkers()
    {
        BatTestSystem system = new();
        system.Changes["a.txt"] = new Dictionary<int, Decorations.Changes.LineChange> { [2] = Decorations.Changes.LineChange.Added };

        BatRunResult result = system.Run([.. Decorated, "--style=changes", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "  a\n+ b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_UnknownThemeDecorated_WarnsForEachInput()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "--theme=nosuch", "a.txt", "a.txt"]);

        string warning = BatRunResult.WarningPrefix + "Unknown theme 'nosuch', using default.\n";
        Assert.AreEqual(new BatRunResult(0, "a\nb\na\nb\n", warning + warning), result);
    }

    [TestMethod]
    [DataRow("--strip-ansi=always", "a.txt", "red\n")]
    [DataRow("--strip-ansi=auto", "a.rs", "red\n")]
    public void Run_StripAnsi_StripsEscapesAlwaysOrForASyntaxOtherThanPlainText(string option, string name, string expected)
    {
        BatTestSystem system = new();
        system.Files[name] = "\u001b[31mred\u001b[0m\n"u8.ToArray();

        BatRunResult result = system.Run([.. Decorated, "--style=plain", option, name]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_StripAnsiAutoOnBinaryContent_ChoosesNoSyntax()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "--strip-ansi=auto", "-l", "nosuch", "b.bin"]);

        Assert.AreEqual(new BatRunResult(0, "File: b.bin   <BINARY>\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_DecorationsNeverWithNumber_WritesTheLinesAsTheyAre()
    {
        BatRunResult result = new BatTestSystem().Run("--decorations=never", "-n", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "a\n\n\n\nb\tc\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'a', 0, (byte)'\n', 0 }, "UTF-16LE")]
    [DataRow(new byte[] { 0xFE, 0xFF, 0, (byte)'a', 0, (byte)'\n' }, "UTF-16BE")]
    public void Run_Utf16File_IsMarkedInTheHeaderAndDecoded(byte[] content, string mark)
    {
        BatTestSystem system = new();
        system.Files["u.txt"] = content;

        BatRunResult result = system.Run([.. Decorated, "--style=header", "u.txt"]);

        Assert.AreEqual(new BatRunResult(0, $"File: u.txt   <{mark}>\na\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_CaretNotation_DrawsControlCharactersInCaretNotation()
    {
        BatRunResult result = new BatTestSystem().Run("--nonprintable-notation=caret", "-A", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "a^J\n^J\n^J\n^J\nb├─┤c^J\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("-A", "x␀y")]
    [DataRow("--binary=as-text", "x\0y")]
    public void Run_StripAnsiAutoOnShownBinaryContent_PrintsIt(string option, string expected)
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "--strip-ansi=auto", option, "b.bin"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_StripAnsiAutoOnStandardInput_SelectsBySyntaxWithoutAPath()
    {
        BatRunResult result = new BatTestSystem { StandardInput = "q\n" }.Run([.. Decorated, "--style=plain", "--strip-ansi=auto"]);

        Assert.AreEqual(new BatRunResult(0, "q\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_StripAnsiAutoOnInvalidUtf8_ReplacesTheBadByte()
    {
        BatTestSystem system = new();
        system.Files["bad.txt"] = [0xFF, (byte)'x', (byte)'\n'];

        BatRunResult result = system.Run([.. Decorated, "--style=plain", "--strip-ansi=auto", "bad.txt"]);

        Assert.AreEqual(new BatRunResult(0, "\uFFFDx\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_StripAnsiNever_WritesTheLines()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "--strip-ansi=never", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_StripAnsiAutoOnAnEmptyFile_SelectsWithoutAFirstLine()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "--strip-ansi=auto", "e.txt"]);

        Assert.AreEqual(new BatRunResult(0, "File: e.txt   <EMPTY>\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_WrapAutoWithAWidth_WrapsByCharacter()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=numbers", "--wrap=auto", "--terminal-width=20", "long.txt"]);

        Assert.AreEqual(new BatRunResult(0, "   1 one two three f\n     our five six se\n     ven\n", string.Empty), result);
    }
}
