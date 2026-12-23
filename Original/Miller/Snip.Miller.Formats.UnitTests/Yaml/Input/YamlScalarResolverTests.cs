using System.Text;
using Snip.Miller.Records;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Each expected value and error was measured with mlr 6.24.0: <c>mlr --iyaml --ojsonl cat</c>.</summary>
[TestClass]
public sealed class YamlScalarResolverTests
{
    private static YamlNode NodeOf(string yaml)
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes(yaml));
        return new YamlDocumentReader(input).ReadDocument()!;
    }

    private static YamlScalarValue Resolve(string yaml) => YamlScalarResolver.Resolve((YamlScalarNode)NodeOf(yaml));

    private static void AssertGives(MillerValueKind kind, string text, string yaml)
    {
        MillerValue value = Resolve(yaml).Value;
        Assert.AreEqual((kind, text), (value.Kind, value.OutputText), yaml);
    }

    [TestMethod]
    [DataRow("~ null Null NULL ---", MillerValueKind.Null, "null")]
    [DataRow("true True TRUE", MillerValueKind.Boolean, "true")]
    [DataRow("false False FALSE", MillerValueKind.Boolean, "false")]
    [DataRow(".nan .NaN .NAN", MillerValueKind.Float, "NaN")]
    [DataRow(".inf .Inf .INF +.inf +.Inf +.INF", MillerValueKind.Float, "+Inf")]
    [DataRow("-.inf -.Inf -.INF", MillerValueKind.Float, "-Inf")]
    public void Resolve_Words_GivesTheirValue(string words, MillerValueKind kind, string text)
    {
        foreach (string word in words.Split(' '))
        {
            AssertGives(kind, text, word);
        }
    }

    [TestMethod]
    [DataRow("yes")]
    [DataRow("tRue")]
    [DataRow("_1")]
    [DataRow(".")]
    [DataRow("._5")]
    [DataRow(".5__0")]
    [DataRow(".5_")]
    [DataRow(".5_e1")]
    [DataRow(".5e_1")]
    [DataRow(".5e999")]
    [DataRow("1e999")]
    [DataRow("1e")]
    [DataRow("0x1.8p1")]
    [DataRow("1:30")]
    [DataRow("<<")]
    [DataRow("2020-02-30")]
    public void Resolve_AnythingElse_StaysText(string text) => AssertGives(MillerValueKind.String, text, text);

    [TestMethod]
    [DataRow("1e3", "1000")]
    [DataRow("08", "8")]
    [DataRow(".5", "0.5")]
    [DataRow(".5_0", "0.5")]
    [DataRow(".5e1_0", "5000000000")]
    [DataRow("5.", "5")]
    [DataRow("1.e2", "100")]
    [DataRow("1._5", "1.5")]
    [DataRow("+.5e1", "5")]
    [DataRow("-0.0", "-0")]
    [DataRow("1e-999", "0")]
    [DataRow("0e99999999999", "0")]
    [DataRow("1e-99999999999", "0")]
    [DataRow("1.7976931348623157e308", null)]
    [DataRow("123456789012345678901234567890", "123456789012345680000000000000")]
    [DataRow("!!float 1_0", "10")]
    public void Resolve_Floats_GivesTheirValue(string yaml, string? text) =>
        AssertGives(MillerValueKind.Float, text ?? MillerNumberFormatter.FormatFloat(double.MaxValue), yaml);

    [TestMethod]
    [DataRow("\"7\"", "7")]
    [DataRow("'~'", "~")]
    [DataRow("!foo 12", "12")]
    [DataRow("!!str 3", "3")]
    [DataRow("!!merge 5", "5")]
    [DataRow("!!binary aGk=", "hi")]
    [DataRow("!!binary \"aG\\r\\nk=\"", "hi")]
    [DataRow("!!binary \"aGl=\"", "hi", DisplayName = "bits left over are ignored")]
    [DataRow("!!timestamp \"2020-01-01\"", "2020-01-01 00:00:00 +0000 UTC")]
    public void Resolve_QuotesAndTags_GivesText(string yaml, string text) => AssertGives(MillerValueKind.String, text, yaml);

    [TestMethod]
    [DataRow("!!int \"5\"", MillerValueKind.Int, "5")]
    [DataRow("! 12", MillerValueKind.Int, "12")]
    [DataRow("!!bool \"true\"", MillerValueKind.Boolean, "true")]
    [DataRow("!!null \"\"", MillerValueKind.Null, "null")]
    [DataRow("!!binary \"\"", MillerValueKind.Empty, "")]
    public void Resolve_TagsOnQuotedText_ReadsTheTextAsTheTagSays(string yaml, MillerValueKind kind, string text) => AssertGives(kind, text, yaml);

    [TestMethod]
    [DataRow("!!int foo", "cannot decode !!str `foo` as a !!int")]
    [DataRow("!!null 3", "cannot decode !!int `3` as a !!null")]
    [DataRow("!!null <<", "cannot decode !!merge `<<` as a !!null")]
    [DataRow("!!bool \"yes\"", "cannot decode !!str `yes` as a !!bool")]
    [DataRow("!!float x", "cannot decode !!str `x` as a !!float")]
    [DataRow("!!float 0xFFFFFFFFFFFFFFFF", "cannot decode !!int `0xFFFFFFFFFFFFFFFF` as a !!float")]
    [DataRow("!!timestamp 5", "cannot decode !!int `5` as a !!timestamp")]
    [DataRow("!!int 2020-01-01", "cannot decode !!str `2020-01-01` as a !!int")]
    [DataRow("!!binary \"@\"", "!!binary value contains invalid base64 data")]
    [DataRow("!!binary \"aG k=\"", "!!binary value contains invalid base64 data")]
    [DataRow("!!binary \"aGk\"", "!!binary value contains invalid base64 data")]
    public void Resolve_TextThatIsNotWhatItsTagSays_Throws(string yaml, string message) =>
        Assert.AreEqual("yaml: " + message, Assert.ThrowsExactly<YamlException>(() => Resolve(yaml)).Message);

    [TestMethod]
    [DataRow("<<", true)]
    [DataRow("!!merge \"<<\"", true)]
    [DataRow("\"<<\"", false)]
    [DataRow("!!str <<", false)]
    [DataRow("<", false)]
    [DataRow("[<<]", false)]
    public void IsMergeKey_Keys_TellsMergesFromText(string yaml, bool expected) =>
        Assert.AreEqual(expected, YamlScalarResolver.IsMergeKey(NodeOf(yaml)));

    [TestMethod]
    [DataRow("a", true)]
    [DataRow("\"1\"", true)]
    [DataRow("<<", true)]
    [DataRow("!!str [1]", true)]
    [DataRow("!!merge [1]", true)]
    [DataRow("1", false)]
    [DataRow("!foo a", false)]
    [DataRow("[a]", false)]
    public void HasTextTag_Keys_GoesByTheTag(string yaml, bool expected)
    {
        YamlSequenceNode aliased = (YamlSequenceNode)NodeOf($"- &x {yaml}\n- *x");

        Assert.AreEqual(expected, YamlScalarResolver.HasTextTag(NodeOf(yaml)));
        Assert.AreEqual(expected, YamlScalarResolver.HasTextTag(aliased.Items[1]));
    }
}
