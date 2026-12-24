namespace Snip.Ripgrep.Matcher;

/// <summary>Pins which patterns rg 16.0.0 refuses line by line, and which it searches for across lines under <c>-U</c>.</summary>
[TestClass]
public sealed class NamedTerminatorTests
{
    [TestMethod]
    [DataRow("a\\nb", LineTerminator.LineFeed, "\\n")]
    [DataRow("a\nb", LineTerminator.LineFeed, "\\n")]
    [DataRow("[\\n]", LineTerminator.LineFeed, "\\n")]
    [DataRow("\\n*", LineTerminator.LineFeed, "\\n")]
    [DataRow("\\x0A", LineTerminator.LineFeed, "\\n")]
    [DataRow("ab|\\n", LineTerminator.LineFeed, "\\n")]
    [DataRow("[^\\x00-\\x09\\x0b-\\x{10ffff}]", LineTerminator.LineFeed, "\\n")]
    [DataRow("[\\r]", LineTerminator.CarriageReturnLineFeed, "\\r")]
    [DataRow("(?x)a # b\n\\n", LineTerminator.LineFeed, "\\n")]
    [DataRow("[\\n\\r]", LineTerminator.CarriageReturnLineFeed, "\\n")]
    [DataRow("e\\r", LineTerminator.CarriageReturnLineFeed, "\\r")]
    [DataRow("\\x00", LineTerminator.Nul, "\\0")]
    [DataRow("[\\x00]", LineTerminator.Nul, "\\0")]
    public void Build_PatternNamingWhatEndsALine_IsRefused(string pattern, LineTerminator terminator, string named)
    {
        RipgrepPatternException refused = Assert.ThrowsExactly<RipgrepPatternException>(() => Build(pattern, terminator));

        StringAssert.StartsWith(refused.ErrorText, $"rg: the literal \"{named}\" is not allowed in a regex\n");
    }

    [TestMethod]
    [DataRow("\\\\n", LineTerminator.LineFeed)]
    [DataRow("[\\na]", LineTerminator.LineFeed)]
    [DataRow("\\s", LineTerminator.LineFeed)]
    [DataRow("(?x) a\nb # c\n", LineTerminator.LineFeed)]
    [DataRow("(?x) a # c\n", LineTerminator.LineFeed)]
    [DataRow("(?s).", LineTerminator.LineFeed)]
    [DataRow("[\\x00a]", LineTerminator.Nul)]
    [DataRow("a\\nb", LineTerminator.Nul)]
    [DataRow("a|\\n", LineTerminator.LineFeed)]
    [DataRow("(a|\\n)", LineTerminator.LineFeed)]
    [DataRow("[\\n]|[a]", LineTerminator.LineFeed)]
    [DataRow("\\n{0}", LineTerminator.LineFeed)]
    [DataRow("a|\\x00", LineTerminator.Nul)]
    [DataRow("a|\\r", LineTerminator.CarriageReturnLineFeed)]
    public void Build_PatternThatMayMatchSomethingElse_IsNotRefused(string pattern, LineTerminator terminator) =>
        Assert.IsFalse(Build(pattern, terminator).SearchesAcrossLines);

    [TestMethod]
    [DataRow("a\\nb", true)]
    [DataRow("\\s", true)]
    [DataRow("[^a]", true)]
    [DataRow("^a", true)]
    [DataRow("a$", true)]
    [DataRow("a\\z", true)]
    [DataRow("(?s:.)", true)]
    [DataRow("(?s)a(?-s:b).", true)]
    [DataRow("(?s-x)a.", true)]
    [DataRow("a.b", false)]
    [DataRow("(?s:a).", false)]
    [DataRow("(?s-s:.)", false)]
    [DataRow("\\bone\\B", false)]
    [DataRow("one|two", false)]
    public void Build_Multiline_SearchesAcrossLinesWhenAMatchMayHoldALineFeed(string pattern, bool expected) =>
        Assert.AreEqual(expected, Build(pattern, LineTerminator.LineFeed, multiline: true).SearchesAcrossLines);

    [TestMethod]
    [DataRow("^a$", false)]
    [DataRow("a\\x00b", true)]
    public void Build_MultilineWithNul_CountsOnlyNulAndNotAnchors(string pattern, bool expected) =>
        Assert.AreEqual(expected, Build(pattern, LineTerminator.Nul, multiline: true).SearchesAcrossLines);

    [TestMethod]
    public void Build_Pcre2_SearchesAcrossLinesWheneverMultilineAndRefusesNothing()
    {
        MatcherOptions options = new() { Patterns = ["e\\n"], Pcre2 = true };

        Assert.IsFalse(RipgrepMatcher.Build(options).SearchesAcrossLines);
        Assert.IsTrue(RipgrepMatcher.Build(options with { Patterns = ["e"], Multiline = true }).SearchesAcrossLines);
    }

    [TestMethod]
    [DataRow("one", false)]
    [DataRow("^one$", false)]
    [DataRow("\\Aone", true)]
    [DataRow("one\\z", true)]
    [DataRow("(?-m)^one", true)]
    [DataRow("(?-m:one)$", false)]
    public void Build_PatternThatNamesTheStartOrEndOfTheText_TestsLinesOneByOne(string pattern, bool expected)
    {
        Assert.AreEqual(expected, Build(pattern, LineTerminator.LineFeed).TestsLinesOneByOne);
        Assert.IsTrue(RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Pcre2 = true }).TestsLinesOneByOne);
    }

    private static RipgrepMatcher Build(string pattern, LineTerminator terminator, bool multiline = false) =>
        RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], LineTerminator = terminator, Multiline = multiline });
}
