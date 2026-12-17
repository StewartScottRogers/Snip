namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class RecordTextSplitterTests
{
    [TestMethod]
    [DataRow("a\nb\r\nc", "\n", "a|b|c")]
    [DataRow("a\nb\r\nc\n", "\r\n", "a|b|c")]
    [DataRow("a\n\n", "\n", "a|")]
    [DataRow("a\rb\r", "\n", "a\rb\r")]
    [DataRow("a\rb\r", "\r", "a|b")]
    [DataRow("a;;b;", ";", "a||b")]
    [DataRow("a;b\r\n", ";", "a|b\r\n")]
    [DataRow("", "\n", "")]
    public void Split_Input_GivesEachRecordsText(string input, string separator, string expected)
    {
        using StringReader reader = new(input);

        List<string> records = [.. RecordTextSplitter.Split(reader, separator)];

        Assert.AreEqual(expected, string.Join("|", records));
    }

    [TestMethod]
    public void Split_SeparatorAcrossBufferBoundary_FindsIt()
    {
        string first = new('x', 65535);
        using StringReader reader = new(first + "::" + "y");

        List<string> records = [.. RecordTextSplitter.Split(reader, "::")];

        Assert.HasCount(2, records);
        Assert.AreEqual(first, records[0]);
        Assert.AreEqual("y", records[1]);
    }

    [TestMethod]
    public void Split_EmptySeparator_ThrowsMillerMessage()
    {
        using StringReader reader = new("a=1\n");

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => RecordTextSplitter.Split(reader, string.Empty));

        Assert.AreEqual("mlr: empty IRS", exception.Message);
    }
}
