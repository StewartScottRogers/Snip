using System.Text;

using Snip.Globset;

namespace Snip.Ignore;

/// <summary>Expected answers were measured on ripgrep 16.0.0 and fd 10.5.2, on Windows and on Linux, with <c>--ignore-file</c> and <c>.ignore</c> files.</summary>
[TestClass]
public sealed class IgnoreRulesTests
{
    [TestMethod]
    [DataRow("a  \nb", "a", IgnoreMatch.Ignored, DisplayName = "Trailing spaces are dropped")]
    [DataRow("a\r\nb\r\n", "b", IgnoreMatch.Ignored, DisplayName = "CRLF ends a line")]
    [DataRow("b\\ \n", "b ", IgnoreMatch.Ignored, DisplayName = "An escaped trailing space is kept")]
    [DataRow("b\\ \r\n", "b ", IgnoreMatch.Ignored, DisplayName = "An escaped trailing space before CRLF is kept")]
    [DataRow(" a\n", " a", IgnoreMatch.Ignored, DisplayName = "A leading space is part of the pattern")]
    [DataRow(" a\n", "a", IgnoreMatch.None, DisplayName = "A leading space is not dropped")]
    [DataRow("\ufeffa\n", "a", IgnoreMatch.Ignored, DisplayName = "A byte order mark is dropped")]
    [DataRow("\ufeff\ufeffa\n", "a", IgnoreMatch.Ignored, DisplayName = "So is a second one")]
    [DataRow("b\n\ufeffa\n", "a", IgnoreMatch.None, DisplayName = "But not on a later line")]
    [DataRow("#a\n", "#a", IgnoreMatch.None, DisplayName = "A hash starts a comment")]
    [DataRow("\\#b\n", "#b", IgnoreMatch.Ignored, DisplayName = "An escaped hash is literal")]
    [DataRow("*\n!#a\n", "#a", IgnoreMatch.Whitelisted, DisplayName = "A hash after ! is literal")]
    [DataRow("\\!a\n", "!a", IgnoreMatch.Ignored, DisplayName = "An escaped ! is literal")]
    [DataRow("*\n!!a\n", "!a", IgnoreMatch.Whitelisted, DisplayName = "Only the first ! negates")]
    [DataRow("*\n!/\n", "a", IgnoreMatch.Ignored, DisplayName = "A negated lone slash matches nothing")]
    [DataRow("a\n!a\na\n", "a", IgnoreMatch.Ignored, DisplayName = "The last matching line decides")]
    [DataRow("a\n!a\n", "a", IgnoreMatch.Whitelisted, DisplayName = "A later negation decides")]
    [DataRow("A\n", "a", IgnoreMatch.None, DisplayName = "Case matters by default")]
    [DataRow("   \n\n", "a", IgnoreMatch.None, DisplayName = "Blank lines match nothing")]
    public void Match_WithOneFile_FollowsItsLinesUnderEitherRules(string content, string path, IgnoreMatch expected)
    {
        AssertMatch(expected, content, path, GlobRules.BeforeRipgrep16);
        AssertMatch(expected, content, path, GlobRules.Ripgrep16);
    }

    [TestMethod]
    [DataRow("a\t\n", "a", IgnoreMatch.Ignored, IgnoreMatch.None, DisplayName = "A trailing tab")]
    [DataRow("a\u00a0\n", "a", IgnoreMatch.Ignored, IgnoreMatch.None, DisplayName = "A trailing no-break space")]
    [DataRow("a\r", "a", IgnoreMatch.Ignored, IgnoreMatch.None, DisplayName = "A carriage return at the end of the file")]
    [DataRow("a\r", "a\r", IgnoreMatch.None, IgnoreMatch.Ignored, DisplayName = "The same, and a name that ends in it")]
    [DataRow("a\\\\ \n", "a\\", IgnoreMatch.None, IgnoreMatch.Ignored, DisplayName = "A space after an escaped backslash")]
    [DataRow("*\n!\n", "a", IgnoreMatch.Whitelisted, IgnoreMatch.Ignored, DisplayName = "A lone !")]
    [DataRow("*\n! \n", "a", IgnoreMatch.Whitelisted, IgnoreMatch.Ignored, DisplayName = "A lone ! before a space")]
    [DataRow("a[/]b\n", "a/b", IgnoreMatch.Ignored, IgnoreMatch.None, DisplayName = "A class that holds a slash")]
    public void Match_WhereTheUpstreamsDiffer_FollowsTheChosenRules(string content, string path, IgnoreMatch fd, IgnoreMatch ripgrep)
    {
        AssertMatch(fd, content, path, GlobRules.BeforeRipgrep16);
        AssertMatch(ripgrep, content, path, GlobRules.Ripgrep16);
    }

    [TestMethod]
    public void Parse_WithSpacesAfterAnEscapedSpace_KeepsOnlyTheEscapedOneForRipgrep16()
    {
        List<IgnoreFileError> errors = [];

        AssertMatch(IgnoreMatch.Ignored, "a\\  \n", "a ", GlobRules.Ripgrep16);
        _ = IgnoreRules.Parse(".ignore", "a\\  \n"u8, caseInsensitive: false, GlobRules.BeforeRipgrep16, errors);

        Assert.AreEqual("a\\", errors.Single().Line);
        Assert.AreEqual(GlobSyntaxError.DanglingEscape, Assert.IsInstanceOfType<GlobSyntaxException>(errors[0].Exception).Error);
    }

    [TestMethod]
    public void Match_WithDirectoryPattern_MatchesOnlyDirectories()
    {
        IgnoreRules rules = IgnoreRules.Parse(".ignore", "s/\n"u8, caseInsensitive: false, GlobRules.BeforeRipgrep16, []);

        Assert.AreEqual(IgnoreMatch.Ignored, Match(rules, "t/s", isDirectory: true));
        Assert.AreEqual(IgnoreMatch.None, Match(rules, "t/s", isDirectory: false));
    }

    [TestMethod]
    public void Match_WhenCaseInsensitive_IgnoresCase()
    {
        IgnoreRules rules = IgnoreRules.Parse(".ignore", "A\n"u8, caseInsensitive: true, GlobRules.BeforeRipgrep16, []);

        Assert.AreEqual(IgnoreMatch.Ignored, Match(rules, "a", isDirectory: false));
    }

    [TestMethod]
    public void Parse_WithInvalidGlobs_ReportsEachAndKeepsTheOtherLines()
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", "{x\na\n!{y  \n"u8, caseInsensitive: false, GlobRules.BeforeRipgrep16, errors);

        Assert.AreEqual(IgnoreMatch.Ignored, Match(rules, "a", isDirectory: false));
        Assert.HasCount(2, errors);
        Assert.AreEqual((".ignore", 1, "{x"), (errors[0].Path, errors[0].LineNumber, errors[0].Line));
        Assert.AreEqual((".ignore", 3, "!{y"), (errors[1].Path, errors[1].LineNumber, errors[1].Line));
        Assert.AreEqual(GlobSyntaxError.UnclosedAlternates, Assert.IsInstanceOfType<GlobSyntaxException>(errors[0].Exception).Error);
    }

    [TestMethod]
    [DataRow(GlobRules.BeforeRipgrep16, IgnoreMatch.None)]
    [DataRow(GlobRules.Ripgrep16, IgnoreMatch.Ignored)]
    public void Parse_WithInvalidUtf8_ReportsTheLineAndReadsOnOnlyForRipgrep16(GlobRules globRules, IgnoreMatch expectedAfterIt)
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", [.. "a\n"u8, 0xff, .. "\nb\n"u8], caseInsensitive: false, globRules, errors);

        Assert.AreEqual(IgnoreMatch.Ignored, Match(rules, "a", isDirectory: false));
        Assert.AreEqual(expectedAfterIt, Match(rules, "b", isDirectory: false));
        Assert.AreEqual((".ignore", 2, null), (errors.Single().Path, errors[0].LineNumber, errors[0].Line));
        Assert.IsInstanceOfType<DecoderFallbackException>(errors[0].Exception);
    }

    private static IgnoreMatch Match(IgnoreRules rules, string path, bool isDirectory) => rules.Find(path, isDirectory) switch
    {
        null => IgnoreMatch.None,
        { IsWhitelist: true } => IgnoreMatch.Whitelisted,
        _ => IgnoreMatch.Ignored,
    };

    private static void AssertMatch(IgnoreMatch expected, string content, string path, GlobRules globRules)
    {
        List<IgnoreFileError> errors = [];

        IgnoreRules rules = IgnoreRules.Parse(".ignore", Encoding.UTF8.GetBytes(content), caseInsensitive: false, globRules, errors);

        Assert.AreEqual(expected, Match(rules, path, isDirectory: false), globRules.ToString());
        Assert.IsEmpty(errors);
    }
}
