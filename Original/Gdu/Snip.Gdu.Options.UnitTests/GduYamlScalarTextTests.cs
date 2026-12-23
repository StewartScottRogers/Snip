namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduYamlScalarTextTests
{
    // Each measured from gdu 6.0.0's --write-config.
    [TestMethod]
    [DataRow("a b", "a b")]
    [DataRow("a:b", "a:b")]
    [DataRow(@"C:\x y", @"C:\x y")]
    [DataRow("é", "é")]
    [DataRow("=", "=")]
    [DataRow("-x", "-x")]
    [DataRow("?x", "?x")]
    [DataRow(".", ".")]
    [DataRow("..b", "..b")]
    [DataRow("NaN", "NaN")]
    [DataRow("_1", "_1")]
    [DataRow("a[]{},#'\"", "a[]{},#'\"")]
    [DataRow("", "\"\"")]
    [DataRow("yes", "\"yes\"")]
    [DataRow("off", "\"off\"")]
    [DataRow("true", "\"true\"")]
    [DataRow("1", "\"1\"")]
    [DataRow("1.5", "\"1.5\"")]
    [DataRow("010", "\"010\"")]
    [DataRow("2001-01-01", "\"2001-01-01\"")]
    [DataRow("null", "\"null\"")]
    [DataRow("~", "\"~\"")]
    [DataRow("-", "'-'")]
    [DataRow("- x", "'- x'")]
    [DataRow("? x", "'? x'")]
    [DataRow("---a", "'---a'")]
    [DataRow("...b", "'...b'")]
    [DataRow("#x", "'#x'")]
    [DataRow("'q'", "'''q'''")]
    [DataRow("%c", "'%c'")]
    [DataRow("a: b", "'a: b'")]
    [DataRow("x #y", "'x #y'")]
    [DataRow("trail:", "'trail:'")]
    [DataRow(" lead", "' lead'")]
    [DataRow("trail ", "'trail '")]
    [DataRow("tab\tx", "\"tab\\tx\"")]
    [DataRow("\U0001F600\u0001\u007f\u0085\u2028\ufeffz\"\\", "\"\\U0001F600\\x01\\x7F\\N\\L\\uFEFFz\\\"\\\\\"")]
    public void Format_Text_IsWhatYamlV3Writes(string text, string expected)
    {
        Assert.AreEqual(expected, GduYamlScalarText.Format(text));
    }

    [TestMethod]
    [DataRow("12:30:45", true)]
    [DataRow("+1:2.5", true)]
    [DataRow("-1_0:59", true)]
    [DataRow("1:2._", true)]
    [DataRow("1:60", false)]
    [DataRow("1:123", false)]
    [DataRow("1::2", false)]
    [DataRow("1:_", false)]
    [DataRow("_1:2", false)]
    [DataRow(":2", false)]
    [DataRow("1:a", false)]
    [DataRow("1:2.a", false)]
    [DataRow("1:2.3.4", false)]
    [DataRow("1x:2", false)]
    public void Format_NumberInBase60_IsQuotedForYaml11(string text, bool isQuoted)
    {
        Assert.AreEqual(isQuoted ? $"\"{text}\"" : text, GduYamlScalarText.Format(text));
    }

    // gdu writes a block scalar and a tag here, which snip's reader does not read.
    [TestMethod]
    [DataRow("a\nb", "\"a\\nb\"")]
    [DataRow("<<", "\"<<\"")]
    public void Format_TextYamlV3WritesInAFormSnipDoesNotRead_IsQuoted(string text, string expected)
    {
        Assert.AreEqual(expected, GduYamlScalarText.Format(text));
    }

    [TestMethod]
    [DataRow("\0\a\b\t\n\v\f\r\u001b\u0085\u00a0\u2028\u2029\u200b\U0001F600é\"\\'/")]
    [DataRow(" : # ")]
    [DataRow("it's")]
    [DataRow("yes")]
    public void Format_AnyText_ReadsBackAsItself(string text)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = $"shell: {GduYamlScalarText.Format(text)}\n";

        Assert.AreEqual(text, GduCommandLine.Parse(["--config-file", "c.yaml"], files).Options!.Shell);
    }

    [TestMethod]
    [DataRow(@"\x41\u00e9\U0001F600\e\_\ z", "Aé\U0001F600\u001b\u00a0 z")]
    [DataRow(@"\xZZ", "xZZ")]
    [DataRow(@"\x4", "x4")]
    [DataRow(@"\uD83D", "uD83D")]
    [DataRow(@"\q", "q")]
    public void Unquote_Escapes_AreDecodedAndUnknownOnesKeepTheirCharacter(string escaped, string expected)
    {
        Assert.AreEqual(expected, GduYamlQuoted.Unquote($"\"{escaped}\"", 0, escaped.Length + 1));
    }
}
