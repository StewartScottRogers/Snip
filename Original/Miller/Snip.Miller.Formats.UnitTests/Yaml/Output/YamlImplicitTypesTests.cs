namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each answer was measured with mlr 6.24.0: <c>mlr --ijson --oyaml cat</c> puts a text in double quotes when it would read as another type.</summary>
[TestClass]
public sealed class YamlImplicitTypesTests
{
    [TestMethod]
    [DataRow("~")]
    [DataRow("<<")]
    [DataRow("true")]
    [DataRow("yes")]
    [DataRow("-.INF")]
    [DataRow("5")]
    [DataRow("1_000")]
    [DataRow("1.")]
    [DataRow(".5")]
    [DataRow(".0_0")]
    [DataRow("-.5E+3")]
    [DataRow("99999999999999999999")]
    [DataRow("0x1F")]
    [DataRow("0xFFFFFFFFFFFFFFFF")]
    [DataRow("+0x7FFFFFFFFFFFFFFF")]
    [DataRow("-0x8000000000000000")]
    [DataRow("0b-101")]
    [DataRow("0o17")]
    [DataRow("1:30")]
    [DataRow("2026-12-23")]
    public void ReadsAsAnotherType_NumberWordOrTimestamp_IsTrue(string text) => Assert.IsTrue(YamlImplicitTypes.ReadsAsAnotherType(text));

    [TestMethod]
    [DataRow("x")]
    [DataRow("tRue")]
    [DataRow("-x")]
    [DataRow(".x")]
    [DataRow(".5e999")]
    [DataRow("1e400")]
    [DataRow("0x")]
    [DataRow("0x1FFFFFFFFFFFFFFFF")]
    [DataRow("+0x8000000000000000")]
    [DataRow("-0x8000000000000001")]
    [DataRow("0b102")]
    [DataRow("0B-101")]
    [DataRow("0b11111111111111111111111111111111111111111111111111111111111111111")]
    [DataRow("1:60")]
    [DataRow("2026-02-30")]
    public void ReadsAsAnotherType_AnythingElse_IsFalse(string text) => Assert.IsFalse(YamlImplicitTypes.ReadsAsAnotherType(text));
}
