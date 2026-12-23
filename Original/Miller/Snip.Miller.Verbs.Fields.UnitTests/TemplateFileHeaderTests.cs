namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0's <c>template -t</c>.</summary>
[TestClass]
public sealed class TemplateFileHeaderTests
{
    [TestMethod]
    [DataRow("a,b,c\n1,2,3\n", new[] { "a", "b", "c" })]
    [DataRow("a,b", new[] { "a", "b" })]
    [DataRow("a,\n", new[] { "a", "" })]
    [DataRow("a,", new[] { "a", "" })]
    [DataRow("a\r", new[] { "a" })]
    [DataRow("a\r\nb\r\n", new[] { "a" })]
    [DataRow("\nq,r\n", new[] { "" })]
    [DataRow("\r\n", new[] { "" })]
    [DataRow("\r", new[] { "" })]
    [DataRow("\"a\",\"b \"\"q\"\" x\",c\r\n", new[] { "a", "b \"q\" x", "c" })]
    [DataRow("\"a\nb\",c\n", new[] { "a\nb", "c" })]
    [DataRow("\"a\r\n\n b\"", new[] { "a\n\n b" })]
    [DataRow("\"a,b\"\n", new[] { "a,b" })]
    [DataRow("\"a\"\r", new[] { "a" })]
    public void Read_FirstRecord_GivesItsNames(string text, string[] expected) => Assert.AreSequenceEqual(expected, TemplateFileHeader.Read(text));

    [TestMethod]
    [DataRow("", "EOF")]
    [DataRow("a,b\"c\n", "parse error on line 1, column 4: bare \" in non-quoted-field")]
    [DataRow("\"a\"b,c\n", "parse error on line 1, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("é,\"é\"x\n", "parse error on line 1, column 7: extraneous or missing \" in quoted-field")]
    [DataRow("\"a\n", "parse error on line 1, column 4: extraneous or missing \" in quoted-field")]
    [DataRow("\"abc", "parse error on line 1, column 5: extraneous or missing \" in quoted-field")]
    [DataRow("\"ab\nc", "record on line 1; parse error on line 2, column 2: extraneous or missing \" in quoted-field")]
    [DataRow("\"a\nb\"x,c\n", "record on line 1; parse error on line 2, column 2: extraneous or missing \" in quoted-field")]
    public void Read_BadHeader_GivesGosMessage(string text, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<FormatException>(() => TemplateFileHeader.Read(text)).Message);
}
