using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Each expected value was measured with mlr 6.24.0: <c>mlr --iyaml --ojsonl cat</c>.</summary>
[TestClass]
public sealed class YamlIntegerTextTests
{
    [TestMethod]
    [DataRow("0", 0)]
    [DataRow("00", 0)]
    [DataRow("-0", 0)]
    [DataRow("+5", 5)]
    [DataRow("017", 15)]
    [DataRow("0o17", 15)]
    [DataRow("0O7", 7)]
    [DataRow("0x1F", 31)]
    [DataRow("0X1f", 31)]
    [DataRow("-0x1f", -31)]
    [DataRow("0b11", 3)]
    [DataRow("0B1", 1)]
    [DataRow("-0b11", -3)]
    [DataRow("-0o7", -7)]
    [DataRow("0b-1", -1)]
    [DataRow("0b+1", 1)]
    [DataRow("0o-7", -7)]
    [DataRow("9223372036854775807", long.MaxValue)]
    [DataRow("-9223372036854775808", long.MinValue)]
    public void Parse_NumbersThatFit_GivesInts(string text, long expected) =>
        Assert.AreEqual(expected, YamlIntegerText.Parse(text)?.Value.IntValue);

    [TestMethod]
    [DataRow("9223372036854775808", "9223372036854775808", "0x8000000000000000")]
    [DataRow("0xffffffffffffffff", "18446744073709551615", "0xffffffffffffffff")]
    public void Parse_NumbersThatFitOnlyUnsigned_GivesFloats(string text, string keyText, string goSyntax)
    {
        YamlScalarValue? number = YamlIntegerText.Parse(text);

        Assert.AreEqual((MillerValueKind.Float, keyText, goSyntax), (number?.Value.Kind, number?.KeyText, number?.GoSyntax));
    }

    [TestMethod]
    [DataRow("+")]
    [DataRow("-")]
    [DataRow("08")]
    [DataRow("0x")]
    [DataRow("-0x")]
    [DataRow("0b")]
    [DataRow("0b+")]
    [DataRow("0b2")]
    [DataRow("0o8")]
    [DataRow("0xG")]
    [DataRow("0B-1")]
    [DataRow("-0b-1")]
    [DataRow("1:30")]
    [DataRow("+9223372036854775808")]
    [DataRow("-9223372036854775809")]
    [DataRow("18446744073709551616")]
    public void Parse_AnythingElse_GivesNull(string text) => Assert.IsNull(YamlIntegerText.Parse(text));
}
