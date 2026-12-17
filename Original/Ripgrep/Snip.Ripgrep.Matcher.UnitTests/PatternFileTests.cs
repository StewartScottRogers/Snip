namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class PatternFileTests
{
    // Measured with the pinned rg 16.0.0: -f with "foo\nBar\n" and with "foo\r\nBar\r\n" both search
    // for foo and Bar; an empty file matches nothing.
    [TestMethod]
    [DataRow("foo\nBar\n", new[] { "foo", "Bar" })]
    [DataRow("foo\r\nBar\r\n", new[] { "foo", "Bar" })]
    [DataRow("foo\n\nBar", new[] { "foo", "", "Bar" })]
    [DataRow("", new string[0])]
    public void ReadPatterns_Content_ReadsOnePatternPerLine(string content, string[] expected)
    {
        IReadOnlyList<string> patterns = PatternFile.ReadPatterns(content);

        CollectionAssert.AreEqual(expected, patterns.ToArray());
    }

    [TestMethod]
    public void ReadPatterns_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PatternFile.ReadPatterns(null!));
    }
}
