using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Tests <see cref="TerminalColour"/>: rg 16.0.0's colour values and escape sequences.</summary>
[TestClass]
public sealed class TerminalColourTests
{
    [TestMethod]
    [DataRow("black", "\e[30m", "\e[38;5;8m")]
    [DataRow("blue", "\e[34m", "\e[38;5;12m")]
    [DataRow("green", "\e[32m", "\e[38;5;10m")]
    [DataRow("Red", "\e[31m", "\e[38;5;9m")]
    [DataRow("cyan", "\e[36m", "\e[38;5;14m")]
    [DataRow("magenta", "\e[35m", "\e[38;5;13m")]
    [DataRow("yellow", "\e[33m", "\e[38;5;11m")]
    [DataRow("WHITE", "\e[37m", "\e[38;5;15m")]
    public void Parse_Name_GivesRgsNormalAndIntenseForeground(string name, string normal, string intense)
    {
        TerminalColour colour = TerminalColour.Parse(name);
        Assert.AreEqual(normal, colour.Sequence(foreground: true, intense: false));
        Assert.AreEqual(intense, colour.Sequence(foreground: true, intense: true));
    }

    [TestMethod]
    public void Sequence_NamedBackground_UsesFortiesAndIntenseFortyEight()
    {
        TerminalColour green = TerminalColour.Parse("green");
        Assert.AreEqual("\e[42m", green.Sequence(foreground: false, intense: false));
        Assert.AreEqual("\e[48;5;10m", green.Sequence(foreground: false, intense: true));
    }

    [TestMethod]
    [DataRow("9", "\e[38;5;9m")]
    [DataRow("0x1f", "\e[38;5;31m")]
    [DataRow("+5", "\e[38;5;5m")]
    [DataRow("0x+5", "\e[38;5;5m")]
    [DataRow("12,13,14", "\e[38;2;12;13;14m")]
    [DataRow("0xFF,0x10,0x01", "\e[38;2;255;16;1m")]
    public void Parse_Number_GivesAnsi256OrRgbWhateverIntense(string text, string expected)
    {
        TerminalColour colour = TerminalColour.Parse(text);
        Assert.AreEqual(expected, colour.Sequence(foreground: true, intense: false));
        Assert.AreEqual(expected, colour.Sequence(foreground: true, intense: true));
    }

    [TestMethod]
    public void Sequence_NumberBackground_UsesFortyEight()
    {
        Assert.AreEqual("\e[48;5;5m", TerminalColour.Parse("5").Sequence(foreground: false, intense: true));
        Assert.AreEqual("\e[48;2;1;2;3m", TerminalColour.Parse("1,2,3").Sequence(foreground: false, intense: false));
    }

    [TestMethod]
    [DataRow("bogus", "unrecognized color name 'bogus'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow(" red", "unrecognized color name ' red'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow("0X1f", "unrecognized color name '0X1f'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow("0x", "unrecognized color name '0x'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow("-0", "unrecognized color name '-0'. Choose from: black, blue, green, red, cyan, magenta, yellow, white")]
    [DataRow("300", "unrecognized ansi256 color number, should be '[0-255]' (or a hex number), but is '300'")]
    [DataRow("ff", "unrecognized ansi256 color number, should be '[0-255]' (or a hex number), but is 'ff'")]
    [DataRow("", "unrecognized ansi256 color number, should be '[0-255]' (or a hex number), but is ''")]
    [DataRow("0x1,0x2", "unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '0x1,0x2'")]
    [DataRow("1,2,3,4", "unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '1,2,3,4'")]
    [DataRow("256,1,1", "unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '256,1,1'")]
    [DataRow("1,256,1", "unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '1,256,1'")]
    [DataRow("1,1,0xzz", "unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '1,1,0xzz'")]
    public void Parse_RefusedValue_ThrowsRgsMessage(string text, string message)
    {
        ColourSpecFormatException error = Assert.ThrowsExactly<ColourSpecFormatException>(() => TerminalColour.Parse(text));
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void ColourSpecFormatException_StandardConstructors_KeepMessageAndCause()
    {
        InvalidOperationException cause = new();
        Assert.AreSame(cause, new ColourSpecFormatException("m", cause).InnerException);
        Assert.IsNotNull(new ColourSpecFormatException().Message);
    }
}
