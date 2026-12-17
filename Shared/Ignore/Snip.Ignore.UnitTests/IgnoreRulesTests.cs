using System.Text;

using Snip.Globset;

namespace Snip.Ignore;

[TestClass]
public sealed class IgnoreRulesTests
{
    [TestMethod]
    [DataRow("a  \nb", "a", IgnoreMatch.Ignored, DisplayName = "Trailing spaces are dropped")]
    [DataRow("a\t\n", "a", IgnoreMatch.Ignored, DisplayName = "A trailing tab is dropped")]
    [DataRow("a\u00a0\n", "a", IgnoreMatch.Ignored, DisplayName = "A trailing no-break space is dropped")]
    [DataRow("a\r\nb\r\n", "b", IgnoreMatch.Ignored, DisplayName = "CRLF ends a line")]
    [DataRow("a\r", "a", IgnoreMatch.Ignored, DisplayName = "A carriage return at the end of the file is dropped")]
    [DataRow("b\\ \n", "b ", IgnoreMatch.Ignored, DisplayName = "An escaped trailing space is kept")]
    [DataRow("b\\ \r\n", "b ", IgnoreMatch.Ignored, DisplayName = "An escaped trailing space before CRLF is kept")]
    [DataRow(" a\n", " a", IgnoreMatch.Ignored, DisplayName = "A leading space is part of the pattern")]
    [DataRow(" a\n", "a", IgnoreMatch.None, DisplayName = "A leading space is not dropped")]
    [DataRow("\ufeffa\n", "a", IgnoreMatch.Ignored, DisplayName = "A byte order mark is dropped")]
    [DataRow("#a\n", "#a", IgnoreMatch.None, DisplayName = "A hash starts a comment")]
    [DataRow("\\#b\n", "#b", IgnoreMatch.Ignored, DisplayName = "An escaped hash is literal")]
    [DataRow("*\n!#a\n", "#a", IgnoreMatch.Whitelisted, DisplayName = "A hash after ! is literal")]
    [DataRow("\\!a\n", "!a", IgnoreMatch.Ignored, DisplayName = "An escaped ! is literal")]
    [DataRow("*\n!!a\n", "!a", IgnoreMatch.Whitelisted, DisplayName = "Only the first ! negates")]
    [DataRow("*\n!\n", "a", IgnoreMatch.Whitelisted, DisplayName = "A lone ! keeps everything")]
    [DataRow("*\n!/\n", "a", IgnoreMatch.Ignored, DisplayName = "A negated lone slash matches nothing")]
    [DataRow("a\n!a\na\n", "a", IgnoreMatch.Ignored, DisplayName = "The last matching line decides")]
    [DataRow("a\n!a\n", "a", IgnoreMatch.Whitelisted, DisplayName = "A later negation decides")]
    [DataRow("A\n", "a", IgnoreMatch.None, DisplayName = "Case matters by default")]
    [DataRow("   \n\n", "a", IgnoreMatch.None, DisplayName = "Blank lines match nothing")]
    public void Match_WithOneFile_FollowsItsLines(string content, string path, IgnoreMatch expected)
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", Encoding.UTF8.GetBytes(content), caseInsensitive: false, errors);

        Assert.AreEqual(expected, rules.Match(path, isDirectory: false));
        Assert.IsEmpty(errors);
    }

    [TestMethod]
    public void Match_WithDirectoryPattern_MatchesOnlyDirectories()
    {
        IgnoreRules rules = IgnoreRules.Parse(".ignore", "s/\n"u8, caseInsensitive: false, []);

        Assert.AreEqual(IgnoreMatch.Ignored, rules.Match("t/s", isDirectory: true));
        Assert.AreEqual(IgnoreMatch.None, rules.Match("t/s", isDirectory: false));
    }

    [TestMethod]
    public void Match_WhenCaseInsensitive_IgnoresCase()
    {
        IgnoreRules rules = IgnoreRules.Parse(".ignore", "A\n"u8, caseInsensitive: true, []);

        Assert.AreEqual(IgnoreMatch.Ignored, rules.Match("a", isDirectory: false));
    }

    [TestMethod]
    public void Parse_WithInvalidGlobs_ReportsEachAndKeepsTheOtherLines()
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", "{x\na\n!{y  \n"u8, caseInsensitive: false, errors);

        Assert.AreEqual(IgnoreMatch.Ignored, rules.Match("a", isDirectory: false));
        Assert.HasCount(2, errors);
        Assert.AreEqual((".ignore", 1, "{x"), (errors[0].Path, errors[0].LineNumber, errors[0].Line));
        Assert.AreEqual((".ignore", 3, "!{y"), (errors[1].Path, errors[1].LineNumber, errors[1].Line));
        Assert.AreEqual(GlobSyntaxError.UnclosedAlternates, Assert.IsInstanceOfType<GlobSyntaxException>(errors[0].Exception).Error);
    }

    [TestMethod]
    public void Parse_WithInvalidUtf8_DropsTheRestOfTheFile()
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", [.. "a\n"u8, 0xff, .. "\nb\n"u8], caseInsensitive: false, errors);

        Assert.AreEqual(IgnoreMatch.Ignored, rules.Match("a", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.None, rules.Match("b", isDirectory: false));
        Assert.IsEmpty(errors);
    }
}
