using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

[TestClass]
public sealed class SgrParserTests
{
    private static readonly TerminalColour Red = TerminalColour.FromAnsi(1);

    [TestMethod]
    public void Parse_PlainText_IsOneDefaultRun()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("plain");

        Assert.HasCount(1, runs);
        Assert.AreEqual(new StyledRun("plain", CellStyle.Default), runs[0]);
    }

    [TestMethod]
    public void Parse_EmptyText_HasNoRuns()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse(string.Empty);

        Assert.IsEmpty(runs);
    }

    [TestMethod]
    public void Parse_ResetInMidText_EndsTheStyledRun()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("a\e[1;31mred\e[0mplain");

        Assert.HasCount(3, runs);
        Assert.AreEqual(new StyledRun("a", CellStyle.Default), runs[0]);
        Assert.AreEqual(new StyledRun("red", new CellStyle(Red, TerminalColour.Default, CellAttributes.Bold)), runs[1]);
        Assert.AreEqual(new StyledRun("plain", CellStyle.Default), runs[2]);
    }

    [TestMethod]
    public void Parse_256ColourAndRgbForms_SetTheColours()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("\e[38;5;208mx\e[48;2;10;20;30my");

        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(208), TerminalColour.Default, CellAttributes.None), runs[0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(208), TerminalColour.FromRgb(10, 20, 30), CellAttributes.None), runs[1].Style);
    }

    [TestMethod]
    public void Parse_StyleThatDoesNotChange_KeepsOneRun()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("\e[31ma\e[31mb\e[1m\e[22mc");

        Assert.HasCount(1, runs);
        Assert.AreEqual("abc", runs[0].Text);
    }

    [TestMethod]
    public void Parse_OtherEscapeSequences_AreRemoved()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("a\e[2Kb\e]8;;http://x\e\\c\e(Bd\e[?25le\e[1 mf");

        Assert.HasCount(1, runs);
        Assert.AreEqual("abcdef", runs[0].Text);
    }

    [TestMethod]
    public void Parse_ControlCharactersAndWideText_AreKept()
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse("a\tb界\u0301");

        Assert.AreEqual("a\tb界\u0301", runs[0].Text);
    }

    [TestMethod]
    public void Parse_InitialStyle_AppliesUntilChanged()
    {
        CellStyle bold = new(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold);

        IReadOnlyList<StyledRun> runs = SgrParser.Parse("a\e[3mb", bold);

        Assert.AreEqual(new StyledRun("a", bold), runs[0]);
        Assert.AreEqual(CellAttributes.Bold | CellAttributes.Italic, runs[1].Style.Attributes);
    }

    [TestMethod]
    public void Parse_NullText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SgrParser.Parse(null!));
    }

    [TestMethod]
    public void Apply_NoParameters_Resets()
    {
        CellStyle styled = new(Red, Red, CellAttributes.Bold);

        Assert.AreEqual(CellStyle.Default, SgrParser.Apply(styled, []));
        Assert.AreEqual(CellStyle.Default, SgrParser.Apply(styled, [0]));
    }

    [TestMethod]
    public void Apply_NullParameters_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SgrParser.Apply(CellStyle.Default, null!));
    }

    [TestMethod]
    [DataRow(1, CellAttributes.Bold)]
    [DataRow(2, CellAttributes.Dim)]
    [DataRow(3, CellAttributes.Italic)]
    [DataRow(4, CellAttributes.Underline)]
    [DataRow(5, CellAttributes.Blink)]
    [DataRow(6, CellAttributes.Blink)]
    [DataRow(7, CellAttributes.Reverse)]
    [DataRow(9, CellAttributes.Strikethrough)]
    public void Apply_AttributeCode_SetsTheAttribute(int code, CellAttributes expected)
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, [code]);

        Assert.AreEqual(expected, style.Attributes);
    }

    [TestMethod]
    [DataRow(22, CellAttributes.Italic | CellAttributes.Underline | CellAttributes.Blink | CellAttributes.Reverse | CellAttributes.Strikethrough)]
    [DataRow(23, CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Underline | CellAttributes.Blink | CellAttributes.Reverse | CellAttributes.Strikethrough)]
    [DataRow(24, CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Italic | CellAttributes.Blink | CellAttributes.Reverse | CellAttributes.Strikethrough)]
    [DataRow(25, CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Italic | CellAttributes.Underline | CellAttributes.Reverse | CellAttributes.Strikethrough)]
    [DataRow(27, CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Italic | CellAttributes.Underline | CellAttributes.Blink | CellAttributes.Strikethrough)]
    [DataRow(29, CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Italic | CellAttributes.Underline | CellAttributes.Blink | CellAttributes.Reverse)]
    public void Apply_OffCode_ClearsItsAttributes(int code, CellAttributes expected)
    {
        CellStyle everything = SgrParser.Apply(CellStyle.Default, [1, 2, 3, 4, 5, 7, 9]);

        CellStyle style = SgrParser.Apply(everything, [code]);

        Assert.AreEqual(expected, style.Attributes);
    }

    [TestMethod]
    [DataRow(30, 0)]
    [DataRow(37, 7)]
    [DataRow(90, 8)]
    [DataRow(97, 15)]
    public void Apply_ForegroundCode_SetsTheAnsiForeground(int code, int index)
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, [code]);

        Assert.AreEqual(TerminalColour.FromAnsi((byte)index), style.Foreground);
        Assert.AreEqual(TerminalColour.Default, style.Background);
    }

    [TestMethod]
    [DataRow(40, 0)]
    [DataRow(47, 7)]
    [DataRow(100, 8)]
    [DataRow(107, 15)]
    public void Apply_BackgroundCode_SetsTheAnsiBackground(int code, int index)
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, [code]);

        Assert.AreEqual(TerminalColour.FromAnsi((byte)index), style.Background);
        Assert.AreEqual(TerminalColour.Default, style.Foreground);
    }

    [TestMethod]
    public void Apply_DefaultColourCodes_ResetEachColour()
    {
        CellStyle coloured = new(Red, Red, CellAttributes.Bold);

        Assert.AreEqual(new CellStyle(TerminalColour.Default, Red, CellAttributes.Bold), SgrParser.Apply(coloured, [39]));
        Assert.AreEqual(new CellStyle(Red, TerminalColour.Default, CellAttributes.Bold), SgrParser.Apply(coloured, [49]));
    }

    [TestMethod]
    public void Apply_ExtendedColours_SetForegroundAndBackground()
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, [38, 2, 255, 128, 0, 48, 5, 17, 4]);

        Assert.AreEqual(TerminalColour.FromRgb(255, 128, 0), style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(17), style.Background);
        Assert.AreEqual(CellAttributes.Underline, style.Attributes);
    }

    [TestMethod]
    [DataRow(new[] { 38 })]
    [DataRow(new[] { 38, 5 })]
    [DataRow(new[] { 38, 5, 256, 1 })]
    [DataRow(new[] { 38, 2, 1, 2 })]
    [DataRow(new[] { 38, 2, 1, 2, 300, 1 })]
    [DataRow(new[] { 38, 7, 1 })]
    [DataRow(new[] { 48, 3, 1 })]
    public void Apply_MalformedExtendedColour_EndsTheParameters(int[] parameters)
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, parameters);

        Assert.AreEqual(CellStyle.Default, style);
    }

    [TestMethod]
    [DataRow(8)]
    [DataRow(10)]
    [DataRow(21)]
    [DataRow(26)]
    [DataRow(58)]
    [DataRow(98)]
    [DataRow(99)]
    [DataRow(108)]
    [DataRow(110)]
    public void Apply_UnknownCode_IsIgnoredAndTheRestApplied(int code)
    {
        CellStyle style = SgrParser.Apply(CellStyle.Default, [code, 1]);

        Assert.AreEqual(CellAttributes.Bold, style.Attributes);
        Assert.AreEqual(TerminalColour.Default, style.Foreground);
        Assert.AreEqual(TerminalColour.Default, style.Background);
    }
}
