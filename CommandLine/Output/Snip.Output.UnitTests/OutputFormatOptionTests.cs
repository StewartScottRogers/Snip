namespace Snip.Output.UnitTests;

[TestClass]
public sealed class OutputFormatOptionTests
{
    [TestMethod]
    [DataRow("text", OutputFormat.Text)]
    [DataRow("json", OutputFormat.Json)]
    public void TryParse_AcceptedValue_ReturnsItsFormat(string value, OutputFormat expected)
    {
        bool parsed = OutputFormatOption.TryParse(value, out OutputFormat format);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, format);
    }

    [TestMethod]
    [DataRow("JSON")]
    [DataRow("yaml")]
    [DataRow("")]
    public void TryParse_OtherValue_ReturnsFalseAndText(string value)
    {
        bool parsed = OutputFormatOption.TryParse(value, out OutputFormat format);

        Assert.IsFalse(parsed);
        Assert.AreEqual(OutputFormat.Text, format);
    }

    [TestMethod]
    public void AcceptedValues_ListsTextThenJson()
    {
        IReadOnlyList<string> values = OutputFormatOption.AcceptedValues;

        CollectionAssert.AreEqual(new[] { "text", "json" }, values.ToArray());
    }

    [TestMethod]
    public void TryParse_NullValue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OutputFormatOption.TryParse(null!, out _));
    }
}
