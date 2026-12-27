namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Measured with mlr 6.24.0: nested JSON input is flattened for <c>--odkvp</c> and <c>--ocsv</c> but not for
/// <c>--ojson</c>, <c>--ojsonl</c> or <c>--oyaml</c>; <c>a.b=1</c> DKVP input is unflattened for JSON, JSON Lines
/// and YAML output, but <c>{"a.b":1}</c> from <c>--ijson</c> or <c>--ijsonl</c> and <c>a.b: 1</c> from <c>--iyaml</c> are not. Nested
/// input is not flattened for <c>--odcf</c>, and <c>a.b: 1</c> from <c>--idcf</c> is unflattened.
/// </summary>
[TestClass]
public sealed class AutoFlattenRuleTests
{
    [TestMethod]
    [DataRow("dkvp", true, true)]
    [DataRow("csv", true, true)]
    [DataRow("dkvp", false, false)]
    [DataRow("json", true, false)]
    [DataRow("jsonl", true, false)]
    [DataRow("yaml", true, false)]
    [DataRow("dcf", true, false)]
    [DataRow("dcf", false, false)]
    public void Flattens_OutputFormat_FlattensOnlyNonJsonOutput(string outputFormat, bool autoFlatten, bool expected)
    {
        Assert.AreEqual(expected, AutoFlattenRule.Flattens(outputFormat, autoFlatten));
    }

    [TestMethod]
    [DataRow("dkvp", "json", true, true)]
    [DataRow("dkvp", "jsonl", true, true)]
    [DataRow("csv", "yaml", true, true)]
    [DataRow("dkvp", "json", false, false)]
    [DataRow("json", "json", true, false)]
    [DataRow("yaml", "json", true, false)]
    [DataRow("dkvp", "csv", true, false)]
    [DataRow("dcf", "json", true, true)]
    [DataRow("dkvp", "dcf", true, false)]
    public void Unflattens_Formats_UnflattensOnlyNonJsonInputForJsonOutput(string inputFormat, string outputFormat, bool autoUnflatten, bool expected)
    {
        Assert.AreEqual(expected, AutoFlattenRule.Unflattens(inputFormat, outputFormat, autoUnflatten));
    }
}
