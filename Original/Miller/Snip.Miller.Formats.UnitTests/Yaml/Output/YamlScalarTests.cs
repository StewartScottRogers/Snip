using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each style was measured with mlr 6.24.0: <c>mlr --ijson --oyaml cat</c>, or <c>put</c> for a computed value.</summary>
[TestClass]
public sealed class YamlScalarTests
{
    [TestMethod]
    [DataRow("x", YamlScalarStyle.Plain)]
    [DataRow("x#y", YamlScalarStyle.Plain)]
    [DataRow("-x", YamlScalarStyle.Plain)]
    [DataRow("\u00a0", YamlScalarStyle.Plain)]
    [DataRow("", YamlScalarStyle.DoubleQuoted)]
    [DataRow("5", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x\ty", YamlScalarStyle.DoubleQuoted)]
    [DataRow("\ud83d\ude00", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x\u2028 y", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x \u2028y", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x \ny", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x\ny ", YamlScalarStyle.DoubleQuoted)]
    [DataRow("x\r\ny", YamlScalarStyle.DoubleQuoted)]
    [DataRow(" x", YamlScalarStyle.SingleQuoted)]
    [DataRow("x ", YamlScalarStyle.SingleQuoted)]
    [DataRow("x: y", YamlScalarStyle.SingleQuoted)]
    [DataRow("x #y", YamlScalarStyle.SingleQuoted)]
    [DataRow("- x", YamlScalarStyle.SingleQuoted)]
    [DataRow("---", YamlScalarStyle.SingleQuoted)]
    [DataRow("[x", YamlScalarStyle.SingleQuoted)]
    [DataRow("x\u2028y", YamlScalarStyle.SingleQuoted)]
    [DataRow("x\ny", YamlScalarStyle.Literal)]
    public void OfText_Text_HasMlrsStyle(string text, object style) =>
        Assert.AreEqual(((YamlScalarStyle)style, text), (YamlScalar.OfText(text).Style, YamlScalar.OfText(text).Text));

    [TestMethod]
    public void OfText_LoneSurrogates_AreBytesOrTheReplacementCharacter()
    {
        Assert.AreEqual(new YamlScalar("/w==", YamlScalarStyle.Plain, IsBinary: true), YamlScalar.OfText("\udcff"));
        Assert.AreEqual(new YamlScalar("7f/vv70=", YamlScalarStyle.Plain, IsBinary: true), YamlScalar.OfText("\udced\udcff\ud800"));
        Assert.AreEqual(new YamlScalar("\u00e9", YamlScalarStyle.Plain), YamlScalar.OfText("\udcc3\udca9"));
        Assert.AreEqual(new YamlScalar("\ufffd\ufffd", YamlScalarStyle.Plain), YamlScalar.OfText("\ud800\ud800"));
    }

    [TestMethod]
    public void OfValue_EachKind_IsWrittenAsMlrDoes()
    {
        Assert.AreEqual(Plain("null"), YamlScalar.OfValue(MillerValue.Null));
        Assert.AreEqual(Plain("null"), YamlScalar.OfValue(MillerValue.Absent));
        Assert.AreEqual(Plain("true"), YamlScalar.OfValue(MillerValue.True));
        Assert.AreEqual(Plain("31"), YamlScalar.OfValue(MillerValue.InferFromText("0x1F")));
        Assert.AreEqual(Plain("-0.5"), YamlScalar.OfValue(MillerValue.InferFromText("-0.50")));
        Assert.AreEqual(Plain("(error)"), YamlScalar.OfValue(MillerValue.Error));
        Assert.AreEqual(new YamlScalar("6162", YamlScalarStyle.DoubleQuoted), YamlScalar.OfValue(MillerValue.FromBytes([0x61, 0x62])));
        Assert.AreEqual(new YamlScalar(string.Empty, YamlScalarStyle.DoubleQuoted), YamlScalar.OfValue(MillerValue.Empty));
    }

    private static YamlScalar Plain(string text) => new(text, YamlScalarStyle.Plain);
}
