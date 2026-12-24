using System.Text;
using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Tests <see cref="HyperlinkFormat"/> and <see cref="HyperlinkAliases"/> against rg 16.0.0's --hyperlink-format.</summary>
[TestClass]
public sealed class HyperlinkFormatTests
{
    private const string Invalid = "invalid hyperlink format: ";

    private static readonly HyperlinkValues Values = new("/C:/T/a.txt"u8.ToArray(), 1, 5, "HOST", string.Empty);

    [TestMethod]
    [DataRow("cursor", "cursor://file/C:/T/a.txt:1:5")]
    [DataRow("file", "file://HOST/C:/T/a.txt")]
    [DataRow("grep+", "grep+:///C:/T/a.txt:1")]
    [DataRow("kitty", "file://HOST/C:/T/a.txt#1")]
    [DataRow("macvim", "mvim://open?url=file:///C:/T/a.txt&line=1&column=5")]
    [DataRow("textmate", "txmt://open?url=file:///C:/T/a.txt&line=1&column=5")]
    [DataRow("vscode", "vscode://file/C:/T/a.txt:1:5")]
    [DataRow("vscode-insiders", "vscode-insiders://file/C:/T/a.txt:1:5")]
    [DataRow("vscodium", "vscodium://file/C:/T/a.txt:1:5")]
    [DataRow("zed", "zed://file/C:/T/a.txt:1:5")]
    [DataRow("f://{wslprefix}{path}", "f:///C:/T/a.txt")]
    [DataRow("A1+-.:{path}", "A1+-.:/C:/T/a.txt")]
    [DataRow("1:{path}", "1:/C:/T/a.txt")]
    [DataRow("f:{path}{line}{line}", "f:/C:/T/a.txt11")]
    [DataRow("file://{host}{path}{{", "file://HOST/C:/T/a.txt{")]
    [DataRow("f:{path}}}x", "f:/C:/T/a.txt}x")]
    public void Render_AliasOrFormat_MatchesRgUrl(string format, string expected) =>
        Assert.AreEqual(expected, Render(format, isWindows: true, Values));

    [TestMethod]
    [DataRow(true, "file:///C:/T/a.txt")]
    [DataRow(false, "file://HOST/C:/T/a.txt")]
    public void Render_DefaultAlias_DependsOnThePlatform(bool isWindows, string expected) =>
        Assert.AreEqual(expected, Render("default", isWindows, Values));

    [TestMethod]
    public void Render_NoLineOrColumn_WritesOneForEach() =>
        Assert.AreEqual("vscode://file/C:/T/a.txt:1:1", Render("vscode", true, Values with { Line = null, Column = null }));

    [TestMethod]
    public void Render_WslPrefix_IsWrittenBeforeThePath() =>
        Assert.AreEqual("file://wsl$/Ubu/C:/T/a.txt", Render("file://{wslprefix}{path}", false, Values with { WslPrefix = "wsl$/Ubu" }));

    [TestMethod]
    [DataRow("none")]
    [DataRow("")]
    public void Parse_NoneOrEmpty_IsEmpty(string format)
    {
        HyperlinkFormat parsed = HyperlinkFormat.Parse(format, isWindows: false);
        Assert.IsTrue(parsed.IsEmpty);
        Assert.AreEqual(0, parsed.Render(Values).Length);
    }

    [TestMethod]
    public void Parse_Format_SplitsLiteralTextAndVariables()
    {
        HyperlinkFormat parsed = HyperlinkFormat.Parse("f:{path}#{line}", isWindows: false);
        Assert.IsFalse(parsed.IsEmpty);
        CollectionAssert.AreEqual(
            new[] { new HyperlinkFormatPart("f:", null), new HyperlinkFormatPart(string.Empty, HyperlinkVariable.Path), new HyperlinkFormatPart("#", null), new HyperlinkFormatPart(string.Empty, HyperlinkVariable.Line) },
            parsed.Parts.ToArray());
    }

    [TestMethod]
    [DataRow("x{path}y{line}:{column}{host}|{wslprefix}", "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:")]
    [DataRow("{path}", "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:")]
    [DataRow(":{path}", "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:")]
    [DataRow("aé:{path}", "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:")]
    [DataRow("f{{:{path}", "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:")]
    [DataRow("nope", "at least a {path} variable is required in a hyperlink format, or otherwise use a valid alias: default, none, cursor, file, grep+, kitty, macvim, textmate, vscode, vscode-insiders, vscodium, zed")]
    [DataRow("{line}", "the {path} variable is required in a hyperlink format")]
    [DataRow("x://{path}:{column}", "the hyperlink format contains a {column} variable, but no {line} variable is present")]
    [DataRow("{bogus}", "invalid hyperlink format variable: 'bogus', choose from: path, line, column, host, wslprefix")]
    [DataRow("f:{}{path}", "invalid hyperlink format variable: '', choose from: path, line, column, host, wslprefix")]
    [DataRow("f:{PATH}", "invalid hyperlink format variable: 'PATH', choose from: path, line, column, host, wslprefix")]
    [DataRow("a{path", "unclosed variable: found '{' without a corresponding '}' following it")]
    [DataRow("a}{path}", "unopened variable: found '}' without a corresponding '{' preceding it")]
    [DataRow("f:{path}}", "unopened variable: found '}' without a corresponding '{' preceding it")]
    public void Parse_RefusedFormat_ThrowsRgsMessage(string format, string message)
    {
        HyperlinkFormatException error = Assert.ThrowsExactly<HyperlinkFormatException>(() => HyperlinkFormat.Parse(format, isWindows: true));
        Assert.AreEqual(Invalid + message, error.Message);
    }

    [TestMethod]
    public void HyperlinkFormatException_StandardConstructors_KeepMessageAndCause()
    {
        InvalidOperationException cause = new();
        Assert.AreSame(cause, new HyperlinkFormatException("m", cause).InnerException);
        Assert.IsNotNull(new HyperlinkFormatException().Message);
    }

    private static string Render(string format, bool isWindows, HyperlinkValues values) =>
        Encoding.UTF8.GetString(HyperlinkFormat.Parse(format, isWindows).Render(values));

    [TestMethod]
    [DataRow("vscode://file/{path}:{line}:{column}")]
    [DataRow("file://{host}{path}{wslprefix}")]
    [DataRow("")]
    public void ToString_IsTheFormat(string format) => Assert.AreEqual(format, HyperlinkFormat.Parse(format, isWindows: false).ToString());
}
