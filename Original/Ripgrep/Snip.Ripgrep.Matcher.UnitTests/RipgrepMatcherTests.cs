namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class RipgrepMatcherTests
{
    // Every match below was measured with the pinned rg 16.0.0 on Windows (rg -o -b), each line passed
    // without its terminator, or under -U the whole text.
    private static string Find(MatcherOptions options, string text) =>
        string.Join(",", RipgrepMatcher.Build(options).FindMatches(text).Select(match => $"{match.Index}:{text.Substring(match.Index, match.Length)}"));

    private static MatcherOptions Patterns(params string[] patterns) => new() { Patterns = patterns };

    [TestMethod]
    [DataRow("foo bar", "0:foo")]
    [DataRow("Foo Bar", "")]
    [DataRow("xfoo_y", "1:foo")]
    public void FindMatches_RegexPattern_FindsCaseSensitiveMatches(string line, string expected)
    {
        MatcherOptions options = Patterns("foo");

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(CaseMode.Insensitive, "foo", "Foo Bar", "0:Foo")]
    [DataRow(CaseMode.Smart, "foo", "Foo Bar", "0:Foo")]
    [DataRow(CaseMode.Smart, "Foo", "foo bar", "")]
    [DataRow(CaseMode.Smart, "\\Sar", "Foo Bar", "4:Bar")]
    [DataRow(CaseMode.Smart, "[A-Z]oo", "foo bar", "")]
    [DataRow(CaseMode.Insensitive, "ÉE", "çafé Ée", "5:Ée")]
    [DataRow(CaseMode.Sensitive, "foo", "Foo Bar", "")]
    public void FindMatches_CaseMode_FollowsRipgrepsCaseRules(CaseMode mode, string pattern, string line, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { Case = mode };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow("foo bar", "0:foo,4:bar")]
    [DataRow("foobar", "")]
    [DataRow("xfoo_y", "")]
    public void FindMatches_WordRegexpWithTwoPatterns_MatchesWholeWordsOnly(string line, string expected)
    {
        MatcherOptions options = Patterns("foo", "bar") with { WordRegexp = true };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    public void FindMatches_WordRegexpEndingInNonAsciiLetter_UsesUnicodeWordCharacters()
    {
        MatcherOptions options = Patterns("\\w+é") with { WordRegexp = true };

        string matches = Find(options, "çafé Ée");

        Assert.AreEqual("0:çafé", matches);
    }

    [TestMethod]
    [DataRow(false, "foo", "0:foo")]
    [DataRow(false, "foo bar", "")]
    [DataRow(true, "foo", "0:foo")]
    public void FindMatches_LineRegexp_MatchesWholeLinesOnly(bool wordRegexp, string line, string expected)
    {
        MatcherOptions options = Patterns("foo") with { LineRegexp = true, WordRegexp = wordRegexp };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(true, "0:a.c")]
    [DataRow(false, "0:a.c,4:abc")]
    public void FindMatches_FixedStrings_ReadsPatternAsLiteral(bool fixedStrings, string expected)
    {
        MatcherOptions options = Patterns("a.c") with { FixedStrings = fixedStrings };

        string matches = Find(options, "a.c abc");

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    public void FindMatches_FixedStringsWithMetaCharacters_MatchesThemLiterally()
    {
        MatcherOptions options = Patterns("(", "\\.+*?)|[]{}^$#&-~") with { FixedStrings = true, LineRegexp = true };

        string matches = Find(options, "\\.+*?)|[]{}^$#&-~");

        Assert.AreEqual("0:\\.+*?)|[]{}^$#&-~", matches);
    }

    [TestMethod]
    [DataRow(CaseMode.Smart, "LU", "")]
    [DataRow(CaseMode.Smart, "lu", "0:Lu")]
    [DataRow(CaseMode.Insensitive, "lu", "0:Lu")]
    public void FindMatches_FixedStringsAndCase_FollowsCaseRules(CaseMode mode, string pattern, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { FixedStrings = true, Case = mode };

        string matches = Find(options, "Lu x");

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    public void FindMatches_EmptyPattern_MatchesEveryPosition()
    {
        MatcherOptions options = Patterns(string.Empty);

        string matches = Find(options, "ab");

        Assert.AreEqual("0:,1:,2:", matches);
    }

    [TestMethod]
    public void FindMatches_NoPatterns_MatchesNothing()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions());

        IReadOnlyList<MatchSpan> matches = matcher.FindMatches("foo");

        Assert.IsEmpty(matches);
        Assert.IsFalse(matcher.SelectsLine("foo"));
    }

    [TestMethod]
    [DataRow(false, "foo bar", true)]
    [DataRow(false, "Foo Bar", false)]
    [DataRow(true, "foo bar", false)]
    [DataRow(true, "Foo Bar", true)]
    public void SelectsLine_InvertMatch_SelectsLinesWithoutAMatch(bool invertMatch, string line, bool expected)
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(Patterns("foo") with { InvertMatch = invertMatch });

        bool selected = matcher.SelectsLine(line);

        Assert.AreEqual(expected, selected);
    }

    [TestMethod]
    public void SelectsLine_InvertMatchWithNoPatterns_SelectsEveryLine()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { InvertMatch = true });

        bool selected = matcher.SelectsLine("foo");

        Assert.IsTrue(selected);
    }

    [TestMethod]
    [DataRow("çafé Ée", "1:af,6:e")]
    [DataRow("xfoo_y", "0:xfoo_y")]
    public void FindMatches_NoUnicode_ReadsWordCharactersAsAscii(string line, string expected)
    {
        MatcherOptions options = Patterns("\\w+") with { NoUnicode = true };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(LineTerminator.LineFeed, "ab\r", "")]
    [DataRow(LineTerminator.LineFeed, "ab", "1:b")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, "ab", "1:b")]
    public void FindMatches_LineEndAnchor_MatchesBeforeTheLineTerminator(LineTerminator terminator, string line, string expected)
    {
        MatcherOptions options = Patterns("b$") with { LineTerminator = terminator };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(LineTerminator.LineFeed, false, "b$", "9:b")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "b$", "1:b,9:b")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "^c", "4:c")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "b.", "")]
    [DataRow(LineTerminator.LineFeed, false, "b.", "1:b\r")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, true, "b.", "1:b\r,9:b\n")]
    public void FindMatches_MultilineWithCrlf_AnchorsAndDotSeeCrlfAsOneTerminator(LineTerminator terminator, bool dotAll, string pattern, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { Multiline = true, MultilineDotAll = dotAll, LineTerminator = terminator };

        string matches = Find(options, "ab\r\ncd\r\nab\n");

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow("one", "one\ntwo", "0:one")]
    [DataRow("^t", "one\ntwo", "")]
    [DataRow("^t", "three", "0:t")]
    [DataRow("o$", "one\ntwo", "6:o")]
    [DataRow("o$", "one two\n", "")]
    [DataRow("e\\nt", "one\ntwo", "2:e\nt")]
    public void FindMatches_NullData_AnchorsSeeNulAsTheLineTerminator(string pattern, string line, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { LineTerminator = LineTerminator.Nul };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow("foo\\nbar", false, false, "0:foo\nbar")]
    [DataRow("o.b", false, false, "")]
    [DataRow("o.b", false, true, "2:o\nb")]
    [DataRow("^ba", false, false, "4:ba,8:ba")]
    [DataRow("r$", false, false, "6:r")]
    [DataRow("bar", true, false, "4:bar")]
    public void FindMatches_Multiline_MatchesAcrossLines(string pattern, bool lineRegexp, bool dotAll, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { Multiline = true, LineRegexp = lineRegexp, MultilineDotAll = dotAll };

        string matches = Find(options, "foo\nbar\nbaz\n");

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(LineTerminator.LineFeed)]
    [DataRow(LineTerminator.CarriageReturnLineFeed)]
    public void Build_LiteralLineFeedWithoutMultiline_ThrowsRipgrepsText(LineTerminator terminator)
    {
        MatcherOptions options = Patterns("foo\\nbar") with { LineTerminator = terminator };

        RipgrepPatternException exception = Assert.ThrowsExactly<RipgrepPatternException>(() => RipgrepMatcher.Build(options));

        Assert.AreEqual("rg: the literal \"\\n\" is not allowed in a regex\n\nConsider enabling multiline mode with the --multiline flag (or -U for short).\nWhen multiline mode is enabled, new line characters can be matched.\n", exception.ErrorText);
        Assert.AreEqual(exception.ErrorText, exception.Message);
    }

    [TestMethod]
    [DataRow("(?<=f)oo", "foo", "1:oo")]
    [DataRow("b(?!ar)", "baz", "0:b")]
    [DataRow("b(?!ar)", "bar", "")]
    public void FindMatches_Pcre2_ReadsLookAround(string pattern, string line, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { Pcre2 = true };

        string matches = Find(options, line);

        Assert.AreEqual(expected, matches);
    }

    [TestMethod]
    [DataRow(new[] { "(" }, false, "rg: regex parse error:\n    (?:()\n    ^\nerror: unclosed group\n")]
    [DataRow(new[] { "a", "(" }, true, "rg: regex parse error:\n    (?:a)|(?:()\n          ^\nerror: unclosed group\n")]
    [DataRow(new[] { "a)" }, false, "rg: regex parse error:\n    (?:a))\n         ^\nerror: unopened group\n")]
    [DataRow(new[] { "[a" }, false, "rg: regex parse error:\n    (?:[a)\n       ^\nerror: unclosed character class\n")]
    [DataRow(new[] { "*" }, false, "rg: regex parse error:\n    (?:*)\n       ^\nerror: repetition operator missing expression\n")]
    [DataRow(new[] { "\\cA" }, false, "rg: regex parse error:\n    (?:\\cA)\n       ^^\nerror: unrecognized escape sequence\n")]
    [DataRow(new[] { "a{2,1}" }, false, "rg: regex parse error:\n    (?:a{2,1})\n        ^^^^^\nerror: invalid repetition count range, the start must be <= the end\n")]
    public void Build_PatternTheRegexCrateRefuses_ThrowsRipgrepsText(string[] patterns, bool wordRegexp, string expected)
    {
        MatcherOptions options = Patterns(patterns) with { WordRegexp = wordRegexp };

        RipgrepPatternException exception = Assert.ThrowsExactly<RipgrepPatternException>(() => RipgrepMatcher.Build(options));

        Assert.AreEqual(expected, exception.ErrorText);
    }

    [TestMethod]
    [DataRow("(", "rg: PCRE2: error compiling pattern at offset 5: missing closing parenthesis\n")]
    [DataRow(")", "rg: PCRE2: error compiling pattern at offset 4: unmatched closing parenthesis\n")]
    [DataRow("a**", "rg: PCRE2: error compiling pattern at offset 5: quantifier does not follow a repeatable item\n")]
    [DataRow("*", "rg: PCRE2: error compiling pattern at offset 3: quantifier does not follow a repeatable item\n")]
    [DataRow("[a", "rg: PCRE2: error compiling pattern at offset 6: missing terminating ] for character class\n")]
    [DataRow("(?P<n>a)**", "rg: PCRE2: error compiling pattern at offset 12: quantifier does not follow a repeatable item\n")]
    [DataRow("[z-a]", "rg: PCRE2: error compiling pattern at offset 6: range out of order in character class\n")]
    public void Build_PatternPcre2Refuses_ThrowsRipgrepsText(string pattern, string expected)
    {
        MatcherOptions options = Patterns(pattern) with { Pcre2 = true };

        RipgrepPatternException exception = Assert.ThrowsExactly<RipgrepPatternException>(() => RipgrepMatcher.Build(options));

        Assert.AreEqual(expected, exception.ErrorText);
    }

    [TestMethod]
    public void Build_PatternPcre2RefusesForAnUnmappedReason_ThrowsDotNetsReasonInRipgrepsForm()
    {
        MatcherOptions options = Patterns("a{2,1}") with { Pcre2 = true };

        RipgrepPatternException exception = Assert.ThrowsExactly<RipgrepPatternException>(() => RipgrepMatcher.Build(options));

        StringAssert.StartsWith(exception.ErrorText, "rg: PCRE2: error compiling pattern at offset ");
    }

    // Measured with rg -r, as the text each group is replaced by.
    [TestMethod]
    [DataRow("(\\w)(?P<w>\\w+) (?P<v>\\w+)", false, "one two", "o|ne|two|ne|two|")]
    [DataRow("(\\w)(?P<w>\\w+) (?P<v>\\w+)", true, "one two", "o|ne|two|ne|two|")]
    [DataRow("(?<w>[eo])(n|r)?.*\\1", true, "one two three", "o|n||o||")]
    [DataRow("(a)|(?P<w>o)", false, "o", "|o||o||")]
    public void FindCaptures_Groups_AreNumberedInOpeningOrder(string pattern, bool pcre2, string line, string expected)
    {
        CapturedMatch match = RipgrepMatcher.Build(Patterns(pattern) with { Pcre2 = pcre2 }).FindCaptures(line)[0];

        string groups = string.Join('|', new[] { "1", "02", "3", "w", "v", "99999999999" }.Select(name =>
            match.FindGroup(name) is MatchSpan group ? line.Substring(group.Index, group.Length) : string.Empty));

        Assert.AreEqual(expected, groups);
        Assert.AreEqual(match.Span, match.FindGroup("0"));
    }

    [TestMethod]
    [DataRow("(?P<first>o)", false)]
    [DataRow("(?<s>o)\\w", true)]
    public void FindMatches_NoUnicodeWithANamedGroup_KeepsTheName(string pattern, bool pcre2) =>
        Assert.AreEqual(pcre2 ? "0:on" : "0:o", Find(Patterns(pattern) with { NoUnicode = true, Pcre2 = pcre2 }, "one"));

    [TestMethod]
    public void FindMatches_NullText_Throws()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(Patterns("a"));

        Assert.ThrowsExactly<ArgumentNullException>(() => matcher.FindMatches((string)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => matcher.FindCaptures((string)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => matcher.SelectsLine((string)null!));
        Assert.IsEmpty(RipgrepMatcher.Build(Patterns()).FindCaptures("a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepMatcher.Build(null!));
    }

    [TestMethod]
    [DataRow("ée", "Ée", false)]
    [DataRow("ée", "éE", true)]
    [DataRow("ÉE", "Ée", true)]
    [DataRow("k", "\u212A", false)]
    [DataRow("S", "\u017F", false)]
    [DataRow("k+", "Kk", true)]
    [DataRow("\\w", "\u212A", false)]
    [DataRow("\\W", "\u212A", true)]
    public void SelectsLine_NoUnicodeIgnoreCase_FoldsOnlyAsciiLetters(string pattern, string line, bool expected)
    {
        MatcherOptions options = Patterns(pattern) with { NoUnicode = true, Case = CaseMode.Insensitive };

        bool selected = RipgrepMatcher.Build(options).SelectsLine(line);

        Assert.AreEqual(expected, selected);
    }

    [TestMethod]
    [DataRow("[\\W]", "é", true)]
    [DataRow("[\\W]", "K", false)]
    [DataRow("[\\W]", "9", false)]
    [DataRow("[\\W]", " ", true)]
    [DataRow("[^\\W]", "é", false)]
    [DataRow("[^\\W]", "K", true)]
    [DataRow("[\\D]", "é", true)]
    [DataRow("[\\D]", "9", false)]
    [DataRow("[^\\D]", "9", true)]
    [DataRow("[\\S]", "é", true)]
    [DataRow("[\\S]", " ", false)]
    [DataRow("[\\Wx]", "x", true)]
    public void SelectsLine_NoUnicodeNegatedPerlClassInsideClass_IsAscii(string pattern, string line, bool expected)
    {
        MatcherOptions options = Patterns(pattern) with { NoUnicode = true, Case = CaseMode.Insensitive };

        bool selected = RipgrepMatcher.Build(options).SelectsLine(line);

        Assert.AreEqual(expected, selected);
    }
}
