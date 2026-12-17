using System.Text;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Pins <see cref="ColouredOutput"/> and <see cref="ColourSpecs"/> to the bytes rg 16.0.0 writes under --color=always.</summary>
[TestClass]
public sealed class ColouredOutputTests
{
    private static readonly byte[] Line = "say hello world"u8.ToArray();

    private static readonly MatchSpan[] Hello = [new(4, 9)];

    [TestMethod]
    public void ColourAlways_LineNumberColumnAndMatch_MatchesRgDefaults()
    {
        // rg --color=always -n --column hello a.txt
        ColourSpecs specs = ColourSpecs.Default(isWindows: false);
        using MemoryStream output = new();
        ColouredOutput.WriteSpec(output, specs.Line, "1"u8);
        output.WriteByte((byte)':');
        ColouredOutput.WriteSpec(output, specs.Column, "5"u8);
        output.WriteByte((byte)':');
        ColouredOutput.WriteMatchedLine(output, Line, Hello, specs);
        Assert.AreEqual("\e[0m\e[32m1\e[0m:\e[0m5\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world", Text(output));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ColourAlways_PathOnWindows_IsCyan() =>
        Assert.AreEqual("\e[0m\e[36ma.txt\e[0m", Written(output => ColouredOutput.WriteSpec(output, ColourSpecs.Default(isWindows: true).Path, "a.txt"u8)));

    [TestMethod]
    public void Default_PathElsewhere_IsMagenta() =>
        Assert.AreEqual("\e[0m\e[35m", ColourSpecs.Default(isWindows: false).Path.SetSequence());

    [TestMethod]
    public void ColourAlways_TwoMatches_ResetsAfterEach() =>
        Assert.AreEqual(
            "\e[0m\e[1m\e[31mhello\e[0m \e[0m\e[1m\e[31mhello\e[0m x",
            Written(output => ColouredOutput.WriteMatchedLine(output, "hello hello x"u8, [new MatchSpan(0, 5), new MatchSpan(6, 11)], ColourSpecs.Default(false))));

    [TestMethod]
    [DataRow("match:fg:green", "say \e[0m\e[1m\e[32mhello\e[0m world")]
    [DataRow("match:bg:blue", "say \e[0m\e[1m\e[31m\e[44mhello\e[0m world")]
    [DataRow("match:style:underline", "say \e[0m\e[1m\e[4m\e[31mhello\e[0m world")]
    [DataRow("match:none", "say hello world")]
    [DataRow("match:fg:0x11,0x22,0x33", "say \e[0m\e[1m\e[38;2;17;34;51mhello\e[0m world")]
    [DataRow("match:fg:9", "say \e[0m\e[1m\e[38;5;9mhello\e[0m world")]
    [DataRow("match:style:intense", "say \e[0m\e[1m\e[38;5;9mhello\e[0m world")]
    [DataRow("highlight:bg:yellow", "\e[0m\e[43msay \e[0m\e[1m\e[31mhello\e[0m\e[43m world\e[0m")]
    public void ColourAlways_OneColorsSpec_MatchesRgBytes(string spec, string expected) =>
        Assert.AreEqual(expected, MatchedLine(spec));

    [TestMethod]
    [DataRow("match:style:underline,match:style:italic,match:style:intense,match:style:bold,match:fg:red,match:bg:blue", "say \e[0m\e[1m\e[3m\e[4m\e[38;5;9m\e[48;5;12mhello\e[0m world")]
    [DataRow("match:fg:red,match:style:bold,match:none,match:bg:green", "say \e[0m\e[42mhello\e[0m world")]
    [DataRow("match:none,match:style:intense", "say \e[0mhello\e[0m world")]
    [DataRow("match:fg:red,match:fg:green", "say \e[0m\e[1m\e[32mhello\e[0m world")]
    [DataRow("match:style:nobold,match:fg:0x11,0x22,0x33", "say \e[0m\e[38;2;17;34;51mhello\e[0m world")]
    [DataRow("match:style:nobold,match:style:nointense,match:fg:red,match:fg:5,match:bg:1,2,3,match:style:intense", "say \e[0m\e[38;5;5m\e[48;2;1;2;3mhello\e[0m world")]
    [DataRow("match:none,match:style:bold,match:style:nobold,match:style:underline,match:style:nounderline,match:style:italic,match:style:noitalic,match:style:intense,match:style:nointense", "say hello world")]
    [DataRow("match:none,highlight:bg:yellow", "say hello world")]
    public void ColourAlways_SeveralColorsSpecs_LaterSpecsWin(string specs, string expected) =>
        Assert.AreEqual(expected, MatchedLine(specs));

    [TestMethod]
    public void ColourAlways_LineAndColumnSpecs_MatchRgBytes()
    {
        // rg --color=always --colors line:style:underline --colors column:none --colors path:bg:blue -n --column hello a.txt
        ColourSpecs specs = Specs("line:style:underline,column:none,path:bg:blue,column:fg:yellow,column:none");
        Assert.AreEqual("\e[0m\e[4m\e[32m1\e[0m", Written(output => ColouredOutput.WriteSpec(output, specs.Line, "1"u8)));
        Assert.AreEqual("\e[0m5\e[0m", Written(output => ColouredOutput.WriteSpec(output, specs.Column, "5"u8)));
        Assert.AreEqual("\e[0m\e[35m\e[44m", specs.Path.SetSequence());
    }

    private static string MatchedLine(string specs) =>
        Written(output => ColouredOutput.WriteMatchedLine(output, Line, Hello, Specs(specs)));

    private static ColourSpecs Specs(string specs)
    {
        // A comma inside an RGB triple belongs to the colour, so specs are split where a field name follows the comma.
        string[] values = System.Text.RegularExpressions.Regex.Split(specs, ",(?=[a-z]+:)");
        return ColourSpecs.Default(isWindows: false).Apply(values.Select(UserColourSpec.Parse));
    }

    private static string Written(Action<Stream> write)
    {
        using MemoryStream output = new();
        write(output);
        return Text(output);
    }

    private static string Text(MemoryStream output) => Encoding.UTF8.GetString(output.ToArray());
}
