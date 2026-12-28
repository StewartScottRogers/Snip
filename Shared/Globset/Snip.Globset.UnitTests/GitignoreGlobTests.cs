namespace Snip.Globset;

[TestClass]
public sealed class GitignoreGlobTests
{
    [TestMethod]
    [DataRow("foo", false, false)]
    [DataRow("foo/", false, true)]
    [DataRow("/foo", true, false)]
    [DataRow("/foo/", true, true)]
    [DataRow("foo/bar", true, false)]
    [DataRow("**/foo", true, false)]
    [DataRow("{a/b,c}", true, false)]
    [DataRow("a[/]b", true, false)]
    public void Parse_WithSlashes_SetsAnchoringAndDirectoryOnly(string pattern, bool isAnchored, bool isDirectoryOnly)
    {
        GitignoreGlob glob = GitignoreGlob.Parse(pattern);

        Assert.AreEqual(pattern, glob.Pattern);
        Assert.AreEqual(isAnchored, glob.IsAnchored);
        Assert.AreEqual(isDirectoryOnly, glob.IsDirectoryOnly);
    }

    [TestMethod]
    [DataRow("foo", "foo", true)]
    [DataRow("foo", "a/b/foo", true)]
    [DataRow("foo", "foo/a", false)]
    [DataRow("foo", "afoo", false)]
    [DataRow("*.rs", "a/x.rs", true)]
    [DataRow("**", "a/b", true)]
    public void IsMatch_WithNoSlash_MatchesTheNameAtAnyDepth(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsMatch(path, isDirectory: false));

    [TestMethod]
    [DataRow("/foo", "foo", true)]
    [DataRow("/foo", "a/foo", false)]
    [DataRow("/*.rs", "x.rs", true)]
    [DataRow("/*.rs", "a/x.rs", false)]
    [DataRow("/**/x", "x", true)]
    [DataRow("/**/x", "a/b/x", true)]
    [DataRow("/", "a", false)]
    [DataRow("//z", "z", false)]
    public void IsMatch_WithLeadingSlash_MatchesOnlyFromTheIgnoreFilesDirectory(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsMatch(path, isDirectory: false));

    [TestMethod]
    [DataRow("bar/foo", "bar/foo", true)]
    [DataRow("bar/foo", "a/bar/foo", false)]
    [DataRow("*/z", "a/z", true)]
    [DataRow("*/z", "z", false)]
    [DataRow("*/z", "a/b/z", false)]
    [DataRow("{b/c,k}", "a/k", false)]
    public void IsMatch_WithSlashInTheMiddle_IsAnchored(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsMatch(path, isDirectory: false));

    [TestMethod]
    [DataRow("**/foo", "foo", true)]
    [DataRow("**/foo", "a/b/foo", true)]
    [DataRow("**/bar/z", "foo/bar/z", true)]
    [DataRow("**/bar/z", "bar/a/z", false)]
    [DataRow("foo/**", "foo/a/b", true)]
    [DataRow("foo/**", "foo", false)]
    public void IsMatch_WithRecursiveStars_MatchesAnyNumberOfDirectories(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsMatch(path, isDirectory: false));

    [TestMethod]
    [DataRow("foo/", "foo")]
    [DataRow("foo/", "a/foo")]
    [DataRow("/foo/", "foo")]
    [DataRow("**/foo/", "a/foo")]
    [DataRow("foo/**/", "foo/bar")]
    [DataRow("*/", "a/b")]
    [DataRow("foo\\/", "a/foo")]
    public void IsMatch_WithTrailingSlash_MatchesDirectoriesOnly(string pattern, string path)
    {
        GitignoreGlob glob = GitignoreGlob.Parse(pattern);

        Assert.IsTrue(glob.IsMatch(path, isDirectory: true));
        Assert.IsFalse(glob.IsMatch(path, isDirectory: false));
    }

    [TestMethod]
    public void IsMatch_WithTwoTrailingSlashes_MatchesNothing() =>
        Assert.IsFalse(GitignoreGlob.Parse("foo//").IsMatch("foo", isDirectory: true));

    [TestMethod]
    [DataRow("a[/]b", GlobRules.BeforeRipgrep16, true)]
    [DataRow("a[/]b", GlobRules.Ripgrep16, false)]
    [DataRow("**[!x]b", GlobRules.BeforeRipgrep16, true)]
    [DataRow("**[!x]b", GlobRules.Ripgrep16, false)]
    [DataRow("a/[!x]", GlobRules.Ripgrep16, true)]
    public void IsMatch_WithClass_MatchesSlashOnlyBeforeRipgrep16(string pattern, GlobRules rules, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern, rules: rules).IsMatch("a/b", isDirectory: false));

    [TestMethod]
    [DataRow("", true)]
    [DataRow("/", true)]
    [DataRow("//", false)]
    [DataRow("\\/", false)]
    [DataRow("a", false)]
    public void IsBlank_IsTrueOnlyForNothingButALeadingSlash(string pattern, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsBlank);

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public void IsMatch_WithCaseOption_FollowsIt(bool caseInsensitive, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse("FOO", caseInsensitive).IsMatch("a/foo", isDirectory: false));

    [TestMethod]
    [DataRow("a[")]
    [DataRow("[]a")]
    [DataRow("[!b")]
    [DataRow("[^b")]
    [DataRow("[")]
    [DataRow("[!")]
    [DataRow("[]")]
    [DataRow("[[-z-a")]
    public void Parse_WithUnclosedClass_MatchesItsTextWhereGlobRejectsIt(string pattern)
    {
        GitignoreGlob glob = GitignoreGlob.Parse(pattern);

        Assert.IsTrue(glob.IsMatch(pattern, isDirectory: false));
        Assert.IsTrue(glob.IsMatch("d/" + pattern, isDirectory: false));
        Assert.IsFalse(glob.IsMatch("a", isDirectory: false));
        Assert.IsFalse(glob.IsMatch("b", isDirectory: false));
        Assert.AreEqual(GlobSyntaxError.UnclosedClass, Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse(pattern)).Error);
    }

    [TestMethod]
    [DataRow("a[*", "a[xyz", true)]
    [DataRow("a[*", "ax", false)]
    [DataRow("a[?", "a[b", true)]
    [DataRow("a[?", "a[", false)]
    [DataRow("a[\\b", "a[b", true)]
    [DataRow("x{[a,[b}", "x[b", true)]
    [DataRow("x{[a,[b}", "x[a,[b", false)]
    [DataRow("[a][", "a[", true)]
    [DataRow("e[/f", "e[/f", true)]
    [DataRow("e[/f", "d/e[/f", false)]
    public void IsMatch_WithUnclosedClass_ReadsWhatFollowsAsGlobSyntax(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern).IsMatch(path, isDirectory: false));

    [TestMethod]
    [DataRow("foo\\", GlobSyntaxError.DanglingEscape)]
    [DataRow("foo\\\\/", GlobSyntaxError.DanglingEscape)]
    [DataRow("/[z-a]/", GlobSyntaxError.InvalidRange)]
    [DataRow("[z-a", GlobSyntaxError.InvalidRange)]
    [DataRow("a[b\\", GlobSyntaxError.DanglingEscape)]
    [DataRow("{[a,b", GlobSyntaxError.UnclosedAlternates)]
    public void Parse_WithInvalidGlob_ThrowsNamingThePatternAsGiven(string pattern, GlobSyntaxError expected)
    {
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => GitignoreGlob.Parse(pattern));

        Assert.AreEqual(expected, exception.Error);
        Assert.AreEqual(pattern, exception.Pattern);
        Assert.AreEqual(expected == GlobSyntaxError.InvalidRange, exception.InvalidRange is not null);
    }

    [TestMethod]
    public void ParseAndIsMatch_WithNull_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GitignoreGlob.Parse(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GitignoreGlob.Parse("a").IsMatch(null!, isDirectory: false));
    }

    /// <summary>Measured with <c>--ignore-file</c> on rg 16.0.0 and fd 10.5.2 for Windows.</summary>
    [TestMethod]
    [DataRow("**\\", "a/y/b", true)]
    [DataRow("/**\\", "a/y/b", true)]
    [DataRow("**\\*.txt", "d/e.txt", true)]
    [DataRow("a/**\\b", "a/y/b", true)]
    [DataRow("a/**\\", "a/b", false)]
    [DataRow("**\\a/b", "a/b", true)]
    [DataRow("**\\b", "a/y/b", true)]
    [DataRow("**\\b", "ab", false)]
    public void IsMatch_WithBackslashBesideDoubleStarAsASeparator_ReadsItAsASlash(string pattern, string path, bool expected) =>
        Assert.AreEqual(expected, GitignoreGlob.Parse(pattern, backslashIsSeparatorBesideDoubleStar: true).IsMatch(path, isDirectory: false));
}
