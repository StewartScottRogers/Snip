namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class RecordTextWindowTests
{
    private static List<string?> ReadAll(TextReader input, string separator, int longestText)
    {
        RecordTextWindow window = new(input, separator, longestText);
        List<string?> records = [];
        while (window.ReadToSeparator() is { } record)
        {
            records.Add(record);
        }

        records.Add(window.Rest());
        return records;
    }

    [TestMethod]
    public void ReadToSeparator_RecordsLongerThanTheWindow_GivesThemWhole()
    {
        string[] records = ["short", new string('x', 200_000), new string('y', 65_536), "end"];
        using StringReader input = new(string.Join("\n", records));

        CollectionAssert.AreEqual(records, ReadAll(input, "\n", RecordTextLimit.LongestText));
    }

    [TestMethod]
    public void ReadToSeparator_LongestRecord_FitsAndOneMoreDoesNot()
    {
        using StringReader tooLong = new("1234567;123456789;");

        CollectionAssert.AreEqual(new[] { "1234567", "1234567", string.Empty }, ReadAll(new StringReader("1234567;1234567;"), ";", 8));
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => ReadAll(tooLong, ";", 8));
        Assert.AreEqual("mlr: the input holds a text of more than 8 characters, which is too long.", exception.Message);
        Assert.ThrowsExactly<MillerFormatException>(() => ReadAll(new StringReader("12345678;"), ";", 8));
    }

    [TestMethod]
    public void Rest_InputThatFails_IsEmpty() =>
        CollectionAssert.AreEqual(new[] { "a=1", "a=2", string.Empty }, ReadAll(new FailingReader("a=1::a=2::a=3:"), "::", RecordTextLimit.LongestText));
}
