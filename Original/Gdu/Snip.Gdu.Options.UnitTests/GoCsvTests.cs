namespace Snip.Gdu.Options;

[TestClass]
public sealed class GoCsvTests
{
    [TestMethod]
    [DataRow("a,,\"b\"\"c\",d", "a||b\"c|d")]
    [DataRow("a\nb", "a")]
    [DataRow("\"a\"\nb", "a")]
    [DataRow("a,", "a|")]
    public void ReadRecord_Fields_SplitAsGoCsv(string text, string expected)
    {
        Assert.IsNull(GoCsv.ReadRecord(text, out IReadOnlyList<string> fields));
        Assert.AreEqual(expected, string.Join('|', fields));
    }

    [TestMethod]
    [DataRow("\"ab", "parse error on line 1, column 4: extraneous or missing \" in quoted-field")]
    [DataRow("a,\"b", "parse error on line 1, column 5: extraneous or missing \" in quoted-field")]
    [DataRow(" \"a\"", "parse error on line 1, column 2: bare \" in non-quoted-field")]
    public void ReadRecord_BadQuotes_GivesGoCsvError(string text, string expected)
    {
        Assert.AreEqual(expected, GoCsv.ReadRecord(text, out _));
    }
}
