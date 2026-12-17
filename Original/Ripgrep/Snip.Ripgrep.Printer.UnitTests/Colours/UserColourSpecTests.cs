using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Tests <see cref="UserColourSpec"/>: reading --colors values and applying them, with rg 16.0.0's messages.</summary>
[TestClass]
public sealed class UserColourSpecTests
{
    private const string FormatHelp = "Valid format is '(path|line|column|match|highlight):(fg|bg|style):(value)'.";

    [TestMethod]
    [DataRow("")]
    [DataRow("match")]
    [DataRow("match:fg")]
    [DataRow("match:style")]
    [DataRow("match:fg:red:x")]
    [DataRow("match:none:x:y")]
    public void Parse_WrongNumberOfFields_ThrowsInvalidFormat(string text)
    {
        ColourSpecFormatException error = Assert.ThrowsExactly<ColourSpecFormatException>(() => UserColourSpec.Parse(text));
        Assert.AreEqual($"invalid color spec format: '{text}'. {FormatHelp}", error.Message);
    }

    [TestMethod]
    [DataRow("nope:fg:red", "unrecognized output type 'nope'. Choose from: path, line, column, match, highlight.")]
    [DataRow("nope:bad", "unrecognized output type 'nope'. Choose from: path, line, column, match, highlight.")]
    [DataRow("match:bad:red", "unrecognized spec type 'bad'. Choose from: fg, bg, style, none.")]
    [DataRow("match:nonsense", "unrecognized spec type 'nonsense'. Choose from: fg, bg, style, none.")]
    [DataRow("match:style:x", "unrecognized style attribute 'x'. Choose from: nobold, bold, nointense, intense, nounderline, underline, noitalic, italic.")]
    [DataRow("match:style:dimmed", "unrecognized style attribute 'dimmed'. Choose from: nobold, bold, nointense, intense, nounderline, underline, noitalic, italic.")]
    [DataRow("match:fg:bogus", "unrecognized color name 'bogus'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    public void Parse_UnrecognizedField_ThrowsRgsMessage(string text, string message)
    {
        ColourSpecFormatException error = Assert.ThrowsExactly<ColourSpecFormatException>(() => UserColourSpec.Parse(text));
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("path:fg:red", ColourOutputType.Path, ColourSpecKind.Foreground)]
    [DataRow("LINE:BG:red", ColourOutputType.Line, ColourSpecKind.Background)]
    [DataRow("column:style:Bold", ColourOutputType.Column, ColourSpecKind.Style)]
    [DataRow("match:none", ColourOutputType.Match, ColourSpecKind.None)]
    [DataRow("highlight:none:ignored", ColourOutputType.Highlight, ColourSpecKind.None)]
    public void Parse_EachForm_ReadsTypeAndKindInAnyCase(string text, ColourOutputType outputType, ColourSpecKind kind)
    {
        UserColourSpec spec = UserColourSpec.Parse(text);
        Assert.AreEqual(outputType, spec.OutputType);
        Assert.AreEqual(kind, spec.Kind);
    }

    [TestMethod]
    public void ApplyTo_StyleOnThenOff_SetsAndClearsEachAttribute()
    {
        ColourSpec on = new[] { "bold", "intense", "underline", "italic" }
            .Aggregate(ColourSpec.None, (spec, style) => UserColourSpec.Parse("match:style:" + style).ApplyTo(spec));
        Assert.AreEqual(new ColourSpec(null, null, true, true, true, true), on);
        ColourSpec off = new[] { "nobold", "nointense", "nounderline", "noitalic" }
            .Aggregate(on, (spec, style) => UserColourSpec.Parse("match:style:" + style).ApplyTo(spec));
        Assert.IsTrue(off.IsNone);
    }

    [TestMethod]
    public void ApplyTo_None_ClearsColoursAndStyles()
    {
        ColourSpec coloured = new(TerminalColour.Parse("red"), TerminalColour.Parse("blue"), true, false, false, false);
        Assert.AreSame(ColourSpec.None, UserColourSpec.Parse("match:none").ApplyTo(coloured));
    }
}
