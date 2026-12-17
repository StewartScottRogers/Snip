namespace Snip.Output.UnitTests;

[TestClass]
public sealed class OutputFormatParserTests
{
    [TestMethod]
    [DataRow(null, OutputFormat.Text)]
    [DataRow("text", OutputFormat.Text)]
    [DataRow("json", OutputFormat.Json)]
    public void TryParse_AbsentOrAcceptedValue_ReturnsItsFormat(string? value, OutputFormat expected)
    {
        bool accepted = OutputFormatParser.TryParse(value, out OutputFormat format);

        Assert.IsTrue(accepted);
        Assert.AreEqual(expected, format);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("JSON")]
    [DataRow("xml")]
    public void TryParse_OtherValue_IsRefused(string value)
    {
        bool accepted = OutputFormatParser.TryParse(value, out OutputFormat format);

        Assert.IsFalse(accepted);
        Assert.AreEqual(OutputFormat.Text, format);
    }
}
