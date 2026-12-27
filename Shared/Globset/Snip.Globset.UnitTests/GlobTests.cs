namespace Snip.Globset;

[TestClass]
public sealed class GlobTests
{
    private static readonly GlobOptions LiteralSeparator = new() { LiteralSeparator = true };

    private static void AssertMatch(bool expected, string pattern, string path, GlobOptions? options = null) =>
        Assert.AreEqual(expected, Glob.Parse(pattern, options).IsMatch(path), $"'{pattern}' against '{path}'");

    [TestMethod]
    [DataRow("abc", "abc", true)]
    [DataRow("abc", "ab", false)]
    [DataRow("abc", "abcd", false)]
    [DataRow("abc", "ABC", false)]
    [DataRow("", "", true)]
    [DataRow("", "a", false)]
    [DataRow("a,b", "a,b", true)]
    [DataRow("é.txt", "é.txt", true)]
    [DataRow("😀", "😀", true)]
    [DataRow("a//b", "a/b", false)]
    public void IsMatch_WithLiterals_MatchesOnlyTheSamePath(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("?.txt", "q.txt", true)]
    [DataRow("?.txt", ".txt", false)]
    [DataRow("?.txt", "é.txt", false)]
    [DataRow("??.txt", "é.txt", true)]
    [DataRow("????.txt", "😀.txt", true)]
    public void IsMatch_WithQuestionMark_MatchesOneUtf8Byte(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("*", "", true)]
    [DataRow("*.rs", "x.rs", true)]
    [DataRow("*.rs", ".rs", true)]
    [DataRow("*.rs", "x.rsx", false)]
    [DataRow("a*c*e", "abcde", true)]
    [DataRow("a*c*e", "abde", false)]
    public void IsMatch_WithStar_MatchesAnyNumberOfBytes(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("a*x", "a/x", true, false)]
    [DataRow("a*x", "a/x", false, true)]
    [DataRow("a?x", "a/x", true, false)]
    [DataRow("a?x", "a/x", false, true)]
    [DataRow("a[/]x", "a/x", true, true)]
    [DataRow("a[!b]x", "a/x", true, true)]
    public void IsMatch_WithLiteralSeparator_KeepsStarAndQuestionMarkFromMatchingSlash(
        string pattern, string path, bool expected, bool literalSeparator) =>
        AssertMatch(expected, pattern, path, new GlobOptions { LiteralSeparator = literalSeparator });

    [TestMethod]
    [DataRow("a[/]x", "a/x", true, false)]
    [DataRow("a[!b]x", "a/x", true, false)]
    [DataRow("a[+-a]x", "a/x", true, false)]
    [DataRow("a[/b]x", "abx", true, true)]
    [DataRow("a[!b]x", "acx", true, true)]
    [DataRow("a/**/x", "a/b/c/x", true, true)]
    [DataRow("a[/]x", "a/x", false, true)]
    public void IsMatch_WithRipgrep16Rules_KeepsClassesFromMatchingSlashWhenTheSeparatorIsLiteral(
        string pattern, string path, bool literalSeparator, bool expected) =>
        AssertMatch(expected, pattern, path, new GlobOptions { LiteralSeparator = literalSeparator, Rules = GlobRules.Ripgrep16 });

    [TestMethod]
    [DataRow("**", "", true)]
    [DataRow("**", "a/b/c", true)]
    [DataRow("**/", "a/b/c", true)]
    [DataRow("**/x", "x", true)]
    [DataRow("**/x", "a/b/x", true)]
    [DataRow("**/x", "/x", true)]
    [DataRow("**/x", "ax", false)]
    [DataRow("**/b/x", "a/b/x", true)]
    [DataRow("**/b/x", "a/b/c/x", false)]
    [DataRow("a/**", "a/b", true)]
    [DataRow("a/**", "a/b/c", true)]
    [DataRow("a/**", "a", false)]
    [DataRow("a/**", "ab/c", false)]
    [DataRow("a/**/x", "a/x", true)]
    [DataRow("a/**/x", "a/b/c/x", true)]
    [DataRow("a/**/x", "a/bx", false)]
    [DataRow("a/**/**/x", "a/x", true)]
    [DataRow("a/**/**", "a/b/c", true)]
    public void IsMatch_WithRecursiveStars_MatchesAnyNumberOfDirectories(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path, LiteralSeparator);

    [TestMethod]
    [DataRow("a**c", "abc", true)]
    [DataRow("a**c", "a/c", false)]
    [DataRow("**.rs", "x.rs", true)]
    [DataRow("**.rs", "a/x.rs", false)]
    [DataRow("a/**x", "a/bx", true)]
    [DataRow("a/**x", "a/b/x", false)]
    [DataRow("a/b**", "a/bc", true)]
    [DataRow("a/b**", "a/b/c", false)]
    [DataRow("a/***", "a/b", true)]
    [DataRow("a/***", "a/b/c", false)]
    [DataRow("***/x", "a/x", true)]
    [DataRow("***/x", "x", false)]
    [DataRow("a**/x", "ab/x", true)]
    [DataRow("a**/x", "a/b/x", false)]
    public void IsMatch_WithDoubleStarElsewhere_TreatsItAsOrdinaryStars(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path, LiteralSeparator);

    [TestMethod]
    [DataRow("[ab]", "b", true)]
    [DataRow("[ab]", "c", false)]
    [DataRow("[ab]", "ab", false)]
    [DataRow("[a-c]", "b", true)]
    [DataRow("[a-c]", "d", false)]
    [DataRow("[a-a]", "a", true)]
    [DataRow("[!a-c]", "d", true)]
    [DataRow("[!a-c]", "b", false)]
    [DataRow("[^a]", "b", true)]
    [DataRow("[^a]", "a", false)]
    [DataRow("[b^]", "^", true)]
    [DataRow("[!^]", "^", false)]
    [DataRow("[]]", "]", true)]
    [DataRow("[!]]", "]", false)]
    [DataRow("[!]]", "a", true)]
    [DataRow("[]-a]", "_", true)]
    [DataRow("[-b]", "-", true)]
    [DataRow("[b-]", "-", true)]
    [DataRow("[--0]", ".", true)]
    [DataRow("[a-c-z]", "-", false)]
    [DataRow("[a-c-z]", "z", true)]
    [DataRow("[a-c-z]", "m", true)]
    [DataRow("[a-z-c]", "c", true)]
    [DataRow("[a-z-c]", "d", false)]
    [DataRow("[a-c-]", "-", true)]
    [DataRow("[*?{]", "*", true)]
    [DataRow("[*?{]", "a", false)]
    [DataRow("[\\-]", "\\", true)]
    [DataRow("a[\\]]c", "a]c", false)]
    [DataRow("a[\\]]c", "a\\]c", true)]
    public void IsMatch_WithClass_MatchesOneMember(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("[é]", "é", false)]
    [DataRow("[é][é]", "é", true)]
    [DataRow("[q-é]", "q", true)]
    [DataRow("[q-é][q-é]", "é", true)]
    [DataRow("[!q][!q]", "é", true)]
    public void IsMatch_WithClassOutsideAscii_MatchesOneUtf8Byte(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("{a,b}", "a", true)]
    [DataRow("{a,b}", "b", true)]
    [DataRow("{a,b}", "c", false)]
    [DataRow("{a,b}", "a,b", false)]
    [DataRow("x{a,b}{c,d}y", "xbcy", true)]
    [DataRow("{a{b,c}d,e}", "acd", true)]
    [DataRow("{a{b,c}d,e}", "e", true)]
    [DataRow("{a{b,c}d,e}", "ad", false)]
    [DataRow("{*.rs,[0-9]}", "7", true)]
    [DataRow("{[,],z}", ",", true)]
    [DataRow("{a\\,b,z}", "a,b", true)]
    [DataRow("{a\\}b,z}", "a}b", true)]
    public void IsMatch_WithAlternates_MatchesAnyOfThem(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path);

    [TestMethod]
    [DataRow("{a/**,q}/x", "a/b/c/x", true)]
    [DataRow("{a/**,q}/x", "a/x", false)]
    [DataRow("{q,a/**}", "a/b/c", true)]
    [DataRow("{a/**x,q}", "a/bx", true)]
    [DataRow("{a/**x,q}", "a/b/x", false)]
    [DataRow("{**/x,q}", "x", true)]
    [DataRow("a/{q,**/x}", "a/x", true)]
    [DataRow("a/{q,**/x}", "a/b/c/x", true)]
    [DataRow("a/{**,q}", "a/b", true)]
    [DataRow("a/{**,q}", "a/b/c", false)]
    [DataRow("a/**{b,c}", "a/d/b", false)]
    public void IsMatch_WithRecursiveStarsInAlternates_ReadsEachAlternateAsItsOwnGlob(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path, LiteralSeparator);

    [TestMethod]
    [DataRow("a{,b}", "a", false, false)]
    [DataRow("a{,b}", "a", true, true)]
    [DataRow("a{,b}", "ab", false, true)]
    [DataRow("a{,b}", "ab", true, true)]
    [DataRow("a{b,}", "a", false, false)]
    [DataRow("a{b,}", "a", true, true)]
    [DataRow("{}a", "a", false, true)]
    [DataRow("{}a", "a", true, true)]
    [DataRow("{,}a", "a", false, true)]
    public void IsMatch_WithEmptyAlternate_MatchesTheEmptyStringOnlyWhenTheOptionIsOn(
        string pattern, string path, bool emptyAlternates, bool expected) =>
        AssertMatch(expected, pattern, path, new GlobOptions { EmptyAlternates = emptyAlternates });

    [TestMethod]
    [DataRow("\\*", "*", true, true)]
    [DataRow("\\*", "a", true, false)]
    [DataRow("\\*", "\\a", false, true)]
    [DataRow("a\\bc", "abc", true, true)]
    [DataRow("a\\bc", "a\\bc", false, true)]
    [DataRow("\\\\", "\\", true, true)]
    [DataRow("a\\", "a\\", false, true)]
    public void IsMatch_WithBackslash_EscapesOnlyWhenTheOptionIsOn(string pattern, string path, bool backslashEscapes, bool expected) =>
        AssertMatch(expected, pattern, path, new GlobOptions { BackslashEscapes = backslashEscapes });

    [TestMethod]
    [DataRow("X.RS", "x.rs", true)]
    [DataRow("x.rs", "X.RS", true)]
    [DataRow("[x-y]", "X", true)]
    [DataRow("[!X]", "x", false)]
    [DataRow("{ABC,Z}", "abc", true)]
    [DataRow("é", "É", false)]
    [DataRow("@", "`", false)]
    [DataRow("[", "{", false)]
    public void IsMatch_WhenCaseInsensitive_FoldsOnlyAsciiLetters(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern == "[" ? "[[]" : pattern, path, new GlobOptions { CaseInsensitive = true });

    [TestMethod]
    public void IsMatch_WithAPatternLongerThanTheStackLimit_StillMatches()
    {
        string literal = new('a', 500);

        Glob glob = Glob.Parse(literal + "*");

        Assert.IsTrue(glob.IsMatch(literal + "b"));
        Assert.IsFalse(glob.IsMatch(literal[1..]));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void IsMatch_WithManyStarsAndNoMatch_DoesNotBacktrack()
    {
        Glob glob = Glob.Parse(string.Concat(Enumerable.Repeat("*a", 40)) + "b");

        Assert.IsFalse(glob.IsMatch(new string('a', 2_000)));
    }

    [TestMethod]
    public void Parse_WithDeeplyNestedAlternates_DoesNotOverflowTheStack()
    {
        const int depth = 20_000;

        Glob glob = Glob.Parse(new string('{', depth) + "a" + new string('}', depth));

        Assert.IsTrue(glob.IsMatch("a"));
    }

    [TestMethod]
    public void Parse_WithRipgrep16Rules_RefusesMoreThan100NestedAlternates()
    {
        GlobOptions options = new() { Rules = GlobRules.Ripgrep16 };
        string deepest = new string('{', 100) + "a" + new string('}', 100);

        Assert.IsTrue(Glob.Parse(deepest + deepest, options).IsMatch("aa"));
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse("{" + deepest + "}", options));
        Assert.AreEqual(GlobSyntaxError.AlternatesNestedTooDeeply, exception.Error);
    }

    [TestMethod]
    [DataRow("[", GlobSyntaxError.UnclosedClass)]
    [DataRow("[a", GlobSyntaxError.UnclosedClass)]
    [DataRow("[a-", GlobSyntaxError.UnclosedClass)]
    [DataRow("[]", GlobSyntaxError.UnclosedClass)]
    [DataRow("[!]", GlobSyntaxError.UnclosedClass)]
    [DataRow("[!", GlobSyntaxError.UnclosedClass)]
    [DataRow("a}", GlobSyntaxError.UnopenedAlternates)]
    [DataRow("{a,b}}", GlobSyntaxError.UnopenedAlternates)]
    [DataRow("a{", GlobSyntaxError.UnclosedAlternates)]
    [DataRow("{{z}", GlobSyntaxError.UnclosedAlternates)]
    [DataRow("{a/**", GlobSyntaxError.UnclosedAlternates)]
    [DataRow("a\\", GlobSyntaxError.DanglingEscape)]
    public void Parse_WithInvalidSyntax_ThrowsTheErrorForIt(string pattern, GlobSyntaxError expected)
    {
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse(pattern));

        Assert.AreEqual(expected, exception.Error);
        Assert.AreEqual(pattern, exception.Pattern);
        Assert.IsNull(exception.InvalidRange);
        Assert.Contains(pattern, exception.Message);
    }

    [TestMethod]
    public void Parse_WithRangeThatEndsBeforeItStarts_ThrowsWithTheRange()
    {
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse("[é-a]"));

        Assert.AreEqual(GlobSyntaxError.InvalidRange, exception.Error);
        Assert.AreEqual((new System.Text.Rune('é'), new System.Text.Rune('a')), exception.InvalidRange);
    }

    [TestMethod]
    public void Parse_WithContinuedRangeThatEndsBeforeItStarts_ThrowsWithTheRange()
    {
        GlobSyntaxException exception = Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse("[a-c-A]"));

        Assert.AreEqual(GlobSyntaxError.InvalidRange, exception.Error);
        Assert.AreEqual((new System.Text.Rune('a'), new System.Text.Rune('A')), exception.InvalidRange);
    }

    [TestMethod]
    public void Pattern_AfterParse_IsTheTextGiven() => Assert.AreEqual("*.{a,b}", Glob.Parse("*.{a,b}").Pattern);

    [TestMethod]
    public void ParseAndIsMatch_WithNull_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => Glob.Parse(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => Glob.Parse("a").IsMatch(null!));
    }

    private static readonly GlobOptions AsOnWindows = new() { LiteralSeparator = true, BackslashIsSeparatorBesideDoubleStar = true };

    /// <summary>Measured with <c>-g</c> on rg 16.0.0 for Windows.</summary>
    [TestMethod]
    [DataRow("**\\", "a/y/b", true)]
    [DataRow("**\\*.txt", "c.txt", true)]
    [DataRow("**\\*.txt", "a/y/c.txt", true)]
    [DataRow("a/**\\b", "a/b", true)]
    [DataRow("a/**\\b", "a/y/z/b", true)]
    [DataRow("a/**\\b", "ab", false)]
    [DataRow("a/**\\", "a/b", false)]
    [DataRow("a/**\\**", "a/y/b", true)]
    [DataRow("**\\**", "a/y/b", true)]
    [DataRow("**\\**\\", "a/y/b", true)]
    [DataRow("**\\**\\x", "a/y/x", true)]
    [DataRow("**\\**\\x", "ax", false)]
    [DataRow("**\\\\b", "b", true)]
    [DataRow("{a/**\\b,x}", "a/y/b", true)]
    [DataRow("a/**\\{b,c}", "a/y/c", true)]
    [DataRow("a**\\b", "ab", true)]
    [DataRow("a\\**\\b", "a*xb", true)]
    public void IsMatch_WithBackslashBesideDoubleStarAsASeparator_ReadsItAsASlash(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path, AsOnWindows);

    [TestMethod]
    [DataRow("**\\")]
    [DataRow("/**\\")]
    [DataRow("a/**\\")]
    public void Parse_WithABackslashAtTheEndByDefault_Throws(string pattern) =>
        Assert.AreEqual(GlobSyntaxError.DanglingEscape, Assert.ThrowsExactly<GlobSyntaxException>(() => Glob.Parse(pattern, LiteralSeparator)).Error);

    /// <summary>Measured on rg 16.0.0 for Linux, where a backslash escapes.</summary>
    [TestMethod]
    [DataRow("a/**\\b", "a/b", true)]
    [DataRow("a/**\\b", "a/y/b", false)]
    [DataRow("**\\*.txt", "c.txt", false)]
    public void IsMatch_WithBackslashAfterDoubleStarByDefault_EscapesWhatFollows(string pattern, string path, bool expected) =>
        AssertMatch(expected, pattern, path, LiteralSeparator);

    [TestMethod]
    [DataRow("**/**/")]
    [DataRow("**/**/**")]
    public void IsMatch_WithOnlyDoubleStarsAndSlashes_MatchesEveryPath(string pattern) =>
        AssertMatch(true, pattern, "a/y/b", LiteralSeparator);
}
