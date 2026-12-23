namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Each expected text was measured with mlr 6.24.0, which writes a list or map used as a key in its error.</summary>
[TestClass]
public sealed class YamlGoSyntaxTests
{
    private static string ErrorOf(string key)
    {
        using StringReader input = new($"? {key}\n: 1\n");
        return Assert.ThrowsExactly<Abstractions.MillerFormatException>(() => new YamlRecordReader(500).ReadRecords(input, TextWriter.Null).ToArray()).Message;
    }

    [TestMethod]
    [DataRow("[]", "[]interface {}{}")]
    [DataRow("{}", "map[string]interface {}{}")]
    [DataRow("[1, \"a\", true, ~, 18446744073709551615]", "[]interface {}{1, \"a\", true, interface {}(nil), 0xffffffffffffffff}")]
    [DataRow("[100000.5, 1000000.5, 1e6, 1e21, 0.0001, 0.00001, -1.5e-7, 123456789.0, -0.0, .nan, -.inf]", "[]interface {}{100000.5, 1.0000005e+06, 1e+06, 1e+21, 0.0001, 1e-05, -1.5e-07, 1.23456789e+08, -0, NaN, -Inf}")]
    [DataRow("[2020-01-02 03:04:05.5, 2020-01-02T03:04:05+05:30]", "[]interface {}{time.Date(2020, time.January, 2, 3, 4, 5, 500000000, time.UTC), time.Date(2020, time.January, 2, 3, 4, 5, 0, time.Location(\"\"))}")]
    [DataRow("{b: 1, a: {2: 3, x: 1, 1.5: 2, true: 3, ~: 5}}", "map[string]interface {}{\"a\":map[interface {}]interface {}{interface {}(nil):5, \"x\":1, 2:3, 1.5:2, true:3}, \"b\":1}")]
    [DataRow(
        "{18446744073709551615: 1, true: 2, 1.5: 3, 1: 4, a: 5, ~: 7, .nan: 8, -1: 9, false: 10, 18446744073709551614: 0, b: 1, 0.5: 1}",
        "map[interface {}]interface {}{interface {}(nil):7, \"a\":5, \"b\":1, 0xfffffffffffffffe:0, 0xffffffffffffffff:1, -1:9, 1:4, NaN:8, 0.5:1, 1.5:3, false:10, true:2}")]
    [DataRow(
        "{2020-01-01: 6, 2019-01-01: 5, 2019-01-01 00:00:00.5: 5, 2020-01-01T00:00:00+05:30: 6, 0000-01-01: 1}",
        "map[interface {}]interface {}{time.Date(0, time.January, 1, 0, 0, 0, 0, time.UTC):1, time.Date(2019, time.January, 1, 0, 0, 0, 0, time.UTC):5, time.Date(2020, time.January, 1, 0, 0, 0, 0, time.Location(\"\")):6, time.Date(2020, time.January, 1, 0, 0, 0, 0, time.UTC):6, time.Date(2019, time.January, 1, 0, 0, 0, 500000000, time.UTC):5}")]
    public void Write_CollectionAsKey_GivesGosText(string key, string expected) =>
        Assert.AreEqual("mlr: yaml: invalid map key: " + expected, ErrorOf(key));

    [TestMethod]
    public void Write_VeryLongValue_IsCutOff()
    {
        YamlScalarValue text = YamlScalarValue.FromText(new string('x', YamlGoSyntax.MaximumLength));

        string written = YamlGoSyntax.Write(new YamlListValue([new YamlListValue([text, text]), text]));

        Assert.IsLessThan(YamlGoSyntax.MaximumLength + 100, written.Length);
    }
}
