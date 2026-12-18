using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;
using static Snip.Ripgrep.Printer.UnitTests.Standard.StandardPrinterColourTests;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>
/// Pins the OSC 8 hyperlinks the printers write against rg 16.0.0 on Windows, measured with <c>rg --color=always --hyperlink-format ...</c>
/// in <c>C:\s\rg118</c> (the measured directory, renamed): a.txt and b.txt as in <see cref="StandardPrinterColourTests"/>.
/// </summary>
[TestClass]
public sealed class StandardPrinterHyperlinkTests
{
    private const string Directory = "/C:/s/rg118/";

    private const string End = "\e]8;;\e\\";

    private static readonly ColourSpecs Defaults = ColourSpecs.Default(isWindows: true);

    [TestMethod]
    public void Print_VscodeWithoutHeading_LinksThePathAndFieldsOfEachLine() =>
        // rg --color=always --hyperlink-format vscode -n --column hello b.txt a.txt
        Assert.AreEqual(
            Start("vscode://file", "b.txt:2:5") + "\e[0m\e[36mb.txt\e[0m:\e[0m\e[32m2\e[0m:\e[0m5\e[0m" + End + ":two \e[0m\e[1m\e[31mhello\e[0m\n"
            + Start("vscode://file", "a.txt:1:5") + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m1\e[0m:\e[0m5\e[0m" + End + ":say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + Start("vscode://file", "a.txt:3:1") + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m3\e[0m:\e[0m1\e[0m" + End + ":\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("vscode") with { WithFilename = true, LineNumber = true, Column = true }, HelloInB(), HelloInA()));

    [TestMethod]
    public void Print_VscodeWithHeading_LinksTheHeadingAndOpensAnEmptyLinkOnEachLine() =>
        // rg --color=always --hyperlink-format vscode --heading hello a.txt b.txt
        Assert.AreEqual(
            Start("vscode://file", "a.txt:1:1") + "\e[0m\e[36ma.txt\e[0m" + End + "\n"
            + Start("vscode://file", "a.txt:1:5") + End + "say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + Start("vscode://file", "a.txt:1:1") + End + "\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n"
            + "\n" + Start("vscode://file", "b.txt:1:1") + "\e[0m\e[36mb.txt\e[0m" + End + "\n"
            + Start("vscode://file", "b.txt:1:5") + End + "two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("vscode") with { WithFilename = true, Heading = true }, HelloInA(), HelloInB()));

    [TestMethod]
    public void Print_LineIndependentFormatWithHeading_LinksOnlyTheHeading() =>
        // rg --color=always --hyperlink-format default --heading -n hello a.txt
        Assert.AreEqual(
            Start("file://", "a.txt") + "\e[0m\e[36ma.txt\e[0m" + End + "\n"
            + "\e[0m\e[32m1\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + "\e[0m\e[32m3\e[0m:\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("default") with { WithFilename = true, Heading = true, LineNumber = true }, HelloInA()));

    [TestMethod]
    public void Print_WithoutFilename_WritesNoHyperlink() =>
        // rg --color=always --hyperlink-format vscode hello a.txt
        Assert.AreEqual(
            "say \e[0m\e[1m\e[31mhello\e[0m world\n\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("vscode"), HelloInA()));

    [TestMethod]
    public void Print_WithoutColour_WritesNoHyperlink() =>
        // rg --hyperlink-format vscode hello b.txt a.txt
        Assert.AreEqual(
            "b.txt:two hello\n",
            Print(Options("vscode") with { WithFilename = true, Colours = null }, HelloInB()));

    [TestMethod]
    public void Print_NullAndContext_EndTheLinkBeforeTheLastSeparator()
    {
        // rg --color=always -0 -n -H --hyperlink-format vscode hello b.txt; rg --color=always -0 -H --hyperlink-format vscode hello b.txt
        Assert.AreEqual(
            Start("vscode://file", "b.txt:2:5") + "\e[0m\e[36mb.txt\e[0m\0\e[0m\e[32m2\e[0m" + End + ":two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("vscode") with { WithFilename = true, LineNumber = true, Null = true }, HelloInB()));
        Assert.AreEqual(
            Start("vscode://file", "b.txt:1:5") + "\e[0m\e[36mb.txt\e[0m" + End + "\0two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("vscode") with { WithFilename = true, Null = true }, HelloInB()));

        // rg --color=always --hyperlink-format vscode -A1 -H hello b.txt
        Assert.AreEqual(
            Start("vscode://file", "b.txt:1:5") + "\e[0m\e[36mb.txt\e[0m" + End + ":two \e[0m\e[1m\e[31mhello\e[0m\n"
            + Start("vscode://file", "b.txt:1:1") + "\e[0m\e[36mb.txt\e[0m" + End + "-three\n",
            Print(
                Options("vscode") with { WithFilename = true, ContextRequested = true },
                File("b.txt", 18, default, Line(2, 4, "two hello\n", (4, 9)), Context(3, 14, "three\n"))));
    }

    [TestMethod]
    public void Print_MatchColourNone_LinksWithoutAColumn() =>
        // rg --color=always --colors match:none --hyperlink-format vscode -H hello b.txt
        Assert.AreEqual(
            Start("vscode://file", "b.txt:1:1") + "\e[0m\e[36mb.txt\e[0m" + End + ":two hello\n",
            Print(Options("vscode") with { WithFilename = true, Colours = Defaults.Apply(UserColourSpec.Parse("match:none")) }, HelloInB()));

    [TestMethod]
    public void Print_Summaries_LinkThePathWithoutLineOrColumn()
    {
        // rg --color=always --hyperlink-format vscode -c hello b.txt a.txt; rg --color=ansi --hyperlink-format default -l hello b.txt a.txt
        Assert.AreEqual(
            Start("vscode://file", "b.txt:1:1") + "\e[0m\e[36mb.txt\e[0m" + End + ":1\n"
            + Start("vscode://file", "a.txt:1:1") + "\e[0m\e[36ma.txt\e[0m" + End + ":2\n",
            Print(Options("vscode") with { Mode = OutputMode.Count, WithFilename = true }, HelloInB(), HelloInA()));
        Assert.AreEqual(
            Start("file://", "b.txt") + "\e[0m\e[36mb.txt\e[0m" + End + "\n",
            Print(Options("default") with { Mode = OutputMode.FilesWithMatches }, HelloInB()));
    }

    [TestMethod]
    public void Print_HostFormat_FillsTheHost() =>
        // rg --color=always --hyperlink-format file://{host}{path} -H hello b.txt
        Assert.AreEqual(
            Start("file://Stewart-Rogers-AI-PC", "b.txt") + "\e[0m\e[36mb.txt\e[0m" + End + ":two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("file://{host}{path}") with { WithFilename = true }, HelloInB()));

    [TestMethod]
    public void Print_PathWithoutAbsoluteForm_WritesNoHyperlink() =>
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m:two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(
                new StandardPrinterOptions { WithFilename = true, Colours = Defaults, Hyperlinks = new PrinterHyperlinks(HyperlinkFormat.Parse("vscode", isWindows: true), "h", string.Empty, _ => null, isWindows: true) },
                HelloInB()));

    [TestMethod]
    public void Print_EmptyFormat_WritesNoHyperlink() =>
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m:two \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Options("none") with { WithFilename = true }, HelloInB()));

    private static StandardPrinterOptions Options(string format) => new()
    {
        Colours = Defaults,
        Hyperlinks = new PrinterHyperlinks(
            HyperlinkFormat.Parse(format, isWindows: true),
            "Stewart-Rogers-AI-PC",
            string.Empty,
            path => @"C:\s\rg118\" + path,
            isWindows: true),
    };

    private static string Start(string prefix, string pathAndPosition) => "\e]8;;" + prefix + Directory + pathAndPosition + "\e\\";
}
