using System.Text.RegularExpressions;

namespace Snip.RustRegex;

[TestClass]
public sealed class RustRegexTranslatorTests
{
    // Each pattern below was measured with the pinned fd 10.5.2 on Windows: fd accepts it and matches as shown.
    [TestMethod]
    [DataRow("a**", "f", true)]
    [DataRow("a*?+", "f", true)]
    [DataRow("a{2}{3}", "aaaaa", false)]
    [DataRow("a{2}{3}", "aaaaaa", true)]
    [DataRow("\\pZ", "a b", true)]
    [DataRow("\\pZ", "ab", false)]
    [DataRow("\\PL", "ab", false)]
    [DataRow("\\p{L}", "a", true)]
    [DataRow("\\x{41}", "A", true)]
    [DataRow("\\x41\\u0042\\U00000043", "ABC", true)]
    [DataRow("\\u{1F600}", "x\U0001F600", true)]
    [DataRow("(?U)a+", "a", true)]
    [DataRow("(?U:a)", "a", true)]
    [DataRow("(?iU-U:A)", "a", true)]
    [DataRow("(?-u)a", "a", true)]
    [DataRow("(?:a)", "a", true)]
    [DataRow("(a)|b", "b", true)]
    [DataRow("a{99999}", "a", false)]
    [DataRow("a{ 2 , 3 }", "aa", true)]
    [DataRow("a{2,}", "aa", true)]
    [DataRow("[a-z-[aeiou]x]", "-", true)]
    [DataRow("[a-z-[aeiou]x]", "1", false)]
    [DataRow("[a[^b]]", "c", true)]
    [DataRow("[a[^b]]", "b", false)]
    [DataRow("[[^b]]", "c", true)]
    [DataRow("[^a[^b]]", "b", true)]
    [DataRow("[^a[^b]]", "a", false)]
    [DataRow("[^[^b]]", "b", true)]
    [DataRow("[[:alpha:]-z]", "1", false)]
    [DataRow("[[:alpha:]-z]", "-", true)]
    [DataRow("[[:^digit:]]", "1", false)]
    [DataRow("[[:foo:]]", "o", true)]
    [DataRow("[]a]", "]", true)]
    [DataRow("[^]a]", "]", false)]
    [DataRow("[-a]", "-", true)]
    [DataRow("[a-]", "-", true)]
    [DataRow("[\\d\\x41\\t\\-\\pL\\p{N}]", "A", true)]
    [DataRow("[\\D]", "1", false)]
    [DataRow("[\\x41-\\x43]", "B", true)]
    [DataRow("\\b{start}x", "x", true)]
    [DataRow("\\b{start}b", "a-b", true)]
    [DataRow("\\b{start}b", "ab", false)]
    [DataRow("b\\b{end}", "b.c", true)]
    [DataRow("\\b{end}c", "b.c", false)]
    [DataRow("\\b{start-half}b", "ab", false)]
    [DataRow("\\b{start-half}b", "b.c", true)]
    [DataRow("a\\b{end-half}", "a-b", true)]
    [DataRow("a\\b{end-half}", "ab", false)]
    [DataRow("\\<b", "a-b", true)]
    [DataRow("\\<b", "ab", false)]
    [DataRow("a\\>", "a-b", true)]
    [DataRow("a\\>", "ab", false)]
    [DataRow("\\b{start}*a", "ab", true)]
    [DataRow("\\b{2}", "x", true)]
    [DataRow("\\-\\t\\A\\z", "-", false)]
    [DataRow("^\\a\\f\\r\\v$", "\a\f\r\v", true)]
    [DataRow("[\\a\\f\\r\\v]", "\v", true)]
    public void Translate_RegexCrateSyntax_MatchesAsFdDoes(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, MatchesAfterTranslation(pattern, name));
    }

    // Each reason and span was measured with the pinned fd 10.5.2 on Windows.
    [TestMethod]
    [DataRow("\\cA", "unrecognized escape sequence", 0, 2)]
    [DataRow("\\e", "unrecognized escape sequence", 0, 2)]
    [DataRow("\\Z", "unrecognized escape sequence", 0, 2)]
    [DataRow("\\é", "unrecognized escape sequence", 0, 2)]
    [DataRow("\\12", "backreferences are not supported", 0, 2)]
    [DataRow("\\0", "backreferences are not supported", 0, 2)]
    [DataRow("a\\", "incomplete escape sequence, reached end of pattern prematurely", 1, 1)]
    [DataRow("(?#c)", "unrecognized flag", 2, 1)]
    [DataRow("(?n)a", "unrecognized flag", 2, 1)]
    [DataRow("(?i#)a", "unrecognized flag", 3, 1)]
    [DataRow("(?(a)b|c)", "unrecognized flag", 2, 1)]
    [DataRow("(?=a)", "look-around, including look-ahead and look-behind, is not supported", 0, 3)]
    [DataRow("(?!a)", "look-around, including look-ahead and look-behind, is not supported", 0, 3)]
    [DataRow("(?<=a)", "look-around, including look-ahead and look-behind, is not supported", 0, 4)]
    [DataRow("(?<!a)", "look-around, including look-ahead and look-behind, is not supported", 0, 4)]
    [DataRow("[a-[b]]", "invalid character class range, the start must be <= the end", 1, 3)]
    [DataRow("[x-[:alpha:]]", "invalid character class range, the start must be <= the end", 1, 3)]
    [DataRow("[\\d-z]", "invalid range boundary, must be a literal", 1, 2)]
    [DataRow("[a-\\w]", "invalid range boundary, must be a literal", 3, 2)]
    [DataRow("[a", "unclosed character class", 0, 1)]
    [DataRow("[a-", "unclosed character class", 0, 1)]
    [DataRow("[\\", "incomplete escape sequence, reached end of pattern prematurely", 1, 1)]
    [DataRow("[\\q]", "unrecognized escape sequence", 1, 2)]
    [DataRow("a{,3}", "repetition quantifier expects a valid decimal", 2, 1)]
    [DataRow("a{x}", "repetition quantifier expects a valid decimal", 2, 1)]
    [DataRow("a{2,x}", "repetition quantifier expects a valid decimal", 4, 1)]
    [DataRow("a{", "unclosed counted repetition", 1, 1)]
    [DataRow("a{2", "unclosed counted repetition", 1, 2)]
    [DataRow("a{2,3", "unclosed counted repetition", 1, 4)]
    [DataRow("a{2,", "unclosed counted repetition", 1, 3)]
    [DataRow("a{2x}", "unclosed counted repetition", 1, 2)]
    [DataRow("a{3,2}", "invalid repetition count range, the start must be <= the end", 1, 5)]
    [DataRow("a{99999999999}", "decimal literal invalid", 2, 11)]
    [DataRow("{2}", "repetition operator missing expression", 0, 1)]
    [DataRow("a|*", "repetition operator missing expression", 2, 1)]
    [DataRow("\\b{x}", "unrecognized special word boundary assertion, valid choices are: start, end, start-half or end-half", 3, 1)]
    [DataRow("\\b{", "found either the beginning of a special word boundary or a bounded repetition on a \\b with an opening brace, but no closing brace", 0, 3)]
    [DataRow("\\b{start", "special word boundary assertion is either unclosed or contains an invalid character", 2, 6)]
    [DataRow("\\b{st!}", "special word boundary assertion is either unclosed or contains an invalid character", 2, 3)]
    [DataRow("[\\b{s", "special word boundary assertion is either unclosed or contains an invalid character", 3, 2)]
    [DataRow("a\\b{q}", "unrecognized special word boundary assertion, valid choices are: start, end, start-half or end-half", 4, 1)]
    [DataRow("[\\<]", "invalid escape sequence found in character class", 1, 2)]
    [DataRow("[\\b{start}]", "invalid escape sequence found in character class", 1, 9)]
    [DataRow("[\\b{2}]", "invalid escape sequence found in character class", 1, 2)]
    [DataRow("[\\B]", "invalid escape sequence found in character class", 1, 2)]
    [DataRow("[\\>-a]", "invalid range boundary, must be a literal", 1, 2)]
    [DataRow("[\\a-\\>]", "invalid range boundary, must be a literal", 4, 2)]
    [DataRow("\\B{start}", "repetition quantifier expects a valid decimal", 3, 1)]
    [DataRow("\\x{41", "incomplete escape sequence, reached end of pattern prematurely", 2, 3)]
    [DataRow("\\x{4G}", "invalid hexadecimal digit", 4, 1)]
    [DataRow("\\xG1", "invalid hexadecimal digit", 2, 1)]
    [DataRow("\\x", "incomplete escape sequence, reached end of pattern prematurely", 2, 1)]
    [DataRow("\\u004", "incomplete escape sequence, reached end of pattern prematurely", 5, 1)]
    [DataRow("\\x{}", "hexadecimal literal empty", 2, 2)]
    [DataRow("\\x{110000}", "hexadecimal literal is not a Unicode scalar value", 3, 6)]
    [DataRow("\\x{D800}", "hexadecimal literal is not a Unicode scalar value", 3, 4)]
    [DataRow("\\x{123456789}", "hexadecimal literal is not a Unicode scalar value", 3, 9)]
    public void Translate_APatternTheRegexCrateRefuses_ThrowsItsReasonAndSpan(string pattern, string reason, int start, int length)
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern));

        Assert.AreEqual(reason, exception.Reason);
        Assert.AreEqual(new Range(start, start + length), exception.Spans[0]);
    }

    // Measured with the pinned fd 10.5.2 on Windows: a caret under each name.
    [TestMethod]
    [DataRow("(?<a>x)(?<a>y)", 3, 10)]
    [DataRow("(?P<a>x)(?P<a>y)", 4, 12)]
    [DataRow("(?<a>x)(?<b>y)(?P<a>z)", 3, 18)]
    public void Translate_ADuplicateCaptureName_MarksBothNames(string pattern, int first, int second)
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern));

        Assert.AreEqual("duplicate capture group name", exception.Reason);
        CollectionAssert.AreEqual(new[] { new Range(first, first + 1), new Range(second, second + 1) }, exception.Spans.ToArray());
    }

    [TestMethod]
    [DataRow("[a&&b]")]
    [DataRow("[a--b]")]
    [DataRow("[a~~b]")]
    [DataRow("[a[^b[^c]]]")]
    [DataRow("[^[^a][^b]]")]
    public void Translate_AClassSetOperationNotYetTranslated_ThrowsNotSupportedException(string pattern)
    {
        Assert.ThrowsExactly<NotSupportedException>(() => RustRegexTranslator.Translate(pattern));
    }

    // Measured with the pinned fd 10.5.2 on Windows, on files with these names (BL-817).
    [TestMethod]
    [DataRow("[\U0001F600]", "\U0001F600")]
    [DataRow("[\U0001F600-\U0001F602]", "\U0001F600 \U0001F601")]
    [DataRow("[\\x{1F601}]", "\U0001F601")]
    [DataRow("[^\U0001F600]", "\U0001F601 \U0001F603 \U00010400 a")]
    [DataRow("[^\U0001F600-\U0001F602]", "\U0001F603 \U00010400 a")]
    [DataRow("[a\U0001F600]", "\U0001F600 a")]
    [DataRow("[a-\U0001F600]", "\U0001F600 \U00010400 a")]
    [DataRow("[^a-\U0001F600]", "\U0001F601 \U0001F603")]
    [DataRow("[\U0001F600\\W]", "\U0001F600 \U0001F601 \U0001F603")]
    [DataRow("[\U0001F600\\w]", "\U0001F600 \U00010400 a")]
    [DataRow("[^\U0001F600\\W]", "\U00010400 a")]
    [DataRow("[x[^\U0001F600]]", "\U0001F601 \U0001F603 \U00010400 a")]
    [DataRow("[[^\U0001F600]]", "\U0001F601 \U0001F603 \U00010400 a")]
    [DataRow("[^[^\U0001F600a]]", "\U0001F600 a")]
    [DataRow("[^[^\U0001F600\\w]a]", "\U0001F600 \U00010400")]
    [DataRow("[\\x{10000}-\\x{10FFFF}]", "\U0001F600 \U0001F601 \U0001F603 \U00010400")]
    [DataRow("[^\\x{10000}-\\x{10FFFF}]", "a")]
    [DataRow("[^\\x{0}-\\x{10FFFF}]", "")]
    [DataRow("\U0001F600+", "\U0001F600 \U0001F600\U0001F600")]
    [DataRow("\\x{1F600}{2}", "\U0001F600\U0001F600")]
    [DataRow("\U0001F600??\U0001F600**", "\U0001F600 \U0001F600\U0001F600")]
    public void Translate_CharactersPastTheBasicPlane_MatchAsOneEach(string pattern, string expected)
    {
        string[] names = ["\U0001F600", "\U0001F601", "\U0001F603", "\U00010400", "a", "\U0001F600\U0001F600"];

        Assert.AreEqual(expected, string.Join(' ', names.Where(name => MatchesAfterTranslation($"^{pattern}$", name))));
    }

    // Measured with the pinned fd 10.5.2 on Windows, on files with these names (BL-936).
    [TestMethod]
    [DataRow("^\\w$", "a \u0903 \u2160")]
    [DataRow("^[\\w]$", "a \u0903 \u2160")]
    [DataRow("^[^\\W]$", "a \u0903 \u2160")]
    [DataRow("^\\W$", "-")]
    [DataRow("^[\\W]$", "-")]
    [DataRow("^\\w+$", "a \u0903 \u2160 a\u0903 \u24B6a")]
    [DataRow("\\b{start}a", "a a\u0903")]
    [DataRow("\\<a", "a a\u0903")]
    [DataRow("a\\b{end}", "a \u24B6a")]
    [DataRow("a\\b{end-half}", "a \u24B6a")]
    [DataRow("\\b{start-half}a", "a a\u0903")]
    public void Translate_WordCharactersThatDotNetHasNot_AreWordCharacters(string pattern, string expected)
    {
        string[] names = ["-", "a", "\u0903", "\u2160", "a\u0903", "\u24B6a"];

        Assert.AreEqual(expected, string.Join(' ', names.Where(name => MatchesAfterTranslation(pattern, name))));
    }

    [TestMethod]
    [DataRow("\\w\\W[\\w\\W]")]
    [DataRow("(?<!\\w)(?!\\w)", "\\b{start-half}\\b{end-half}")]
    public void TranslateKeepingWordClasses_WordClasses_StayDotNets(string expected, string? pattern = null)
    {
        Assert.AreEqual(expected, RustRegexTranslator.TranslateKeepingWordClasses(pattern ?? expected).ToString());
        Assert.AreEqual(expected, RustRegexTranslator.TranslateKeepingCharactersWhole(pattern ?? expected).ToString());
    }

    [TestMethod]
    [DataRow("[\\x{100}-\\x{FFFF}]", "[\\u0100-\\uD7FF\\uE000-\\uFFFF]")]
    [DataRow("[\\x{1F600}]", "(?:[\\uD83D][\\uDE00])")]
    [DataRow("[\\x{1F600}-\\x{20000}]", "(?:[\\uD83D][\\uDE00-\\uDFFF]|[\\uD83E-\\uD83F][\\uDC00-\\uDFFF]|[\\uD840][\\uDC00])")]
    [DataRow("[^\\x{0}-\\x{FFFF}]", "[^\\u0000-\\uD7FF\\uE000-\\uFFFF]")]
    [DataRow("[a\\x{10000}-\\x{10FFFF}]", "(?:[\\uD800-\\uDBFF][\\uDC00-\\uDFFF]|[\\u0061-[\\uD800-\\uDFFF]])")]
    public void Translate_AClassWithSurrogatesInItsReach_WritesPairsBesideIt(string pattern, string expected) =>
        Assert.AreEqual(expected, RustRegexTranslator.Translate(pattern).ToString());

    [TestMethod]
    [DataRow("\U0001F600+", "\\U0001F600+")]
    [DataRow("\\x{1F600}a\\x41", "\\U0001F600a\\u0041")]
    [DataRow("[a\U0001F600-\U0001F602]", "[\\u0061\\U0001F600-\\U0001F602]")]
    [DataRow("[^\U0001F600]", "[^\\U0001F600]")]
    [DataRow("[a-\U0001F600]", "[\\u0061-\\uD7FF\\uE000-\\uFFFF\\U00010000-\\U0001F600]")]
    public void TranslateKeepingCharactersWhole_CharactersPastTheBasicPlane_AreOneEscapeEach(string pattern, string expected) =>
        Assert.AreEqual(expected, RustRegexTranslator.TranslateKeepingCharactersWhole(pattern).ToString());

    [TestMethod]
    public void Translate_HalfASurrogatePair_IsCopied() => Assert.AreEqual("\uD83Da", RustRegexTranslator.Translate("\uD83Da").ToString());

    [TestMethod]
    public void Translate_HalfASurrogatePairInAClass_IsTheReplacementCharacter() => Assert.IsTrue(MatchesAfterTranslation("[\uD83D]", "\uFFFD"));

    [TestMethod]
    [DataRow("[[:^xdigit:]]", "g", true)]
    [DataRow("[[:alphabetical:]]", "[", false)]
    [DataRow("[[:alphabetical:]]", "b", true)]
    [DataRow("[[:", null, false)]
    public void Translate_ANameInBracketsAndColons_IsLookedForOnlyAsFarAsNamesGo(string pattern, string? name, bool expected)
    {
        if (name is null)
        {
            Assert.AreEqual("unclosed character class", Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern)).Reason);
            return;
        }

        Assert.AreEqual(expected, MatchesAfterTranslation(pattern, name));
    }

    [TestMethod]
    [DataRow(250, false)]
    [DataRow(251, true)]
    [DataRow(200_000, true)]
    public void Translate_ClassesInOneAnother_AreRefusedPast250(int classes, bool isRefused)
    {
        string pattern = new string('[', classes) + "a" + new string(']', classes);
        const int FirstRefused = 250;

        if (!isRefused)
        {
            Assert.AreEqual("[\\u0061]", RustRegexTranslator.Translate(pattern).ToString());
            return;
        }

        RegexSyntaxException refusal = Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern));
        Assert.AreEqual("exceed the maximum number of nested parentheses/brackets (250)", refusal.Reason);
        Assert.AreEqual(FirstRefused, refusal.Spans[0].Start.Value);
    }

    // The regex crate names an error of syntax before one of depth. Reasons and spans are those of fd 10.5.2.
    [TestMethod]
    [DataRow("", "z-a", 300, "", "invalid character class range, the start must be <= the end", 300)]
    [DataRow("", "a", 299, "", "unclosed character class", 0)]
    [DataRow("", "a", 300, "(", "unclosed group", 601)]
    [DataRow("", "a", 300, ")", "unopened group", 601)]
    [DataRow("", "a", 300, "[z-a]", "invalid character class range, the start must be <= the end", 602)]
    [DataRow("(?x)", "a", 300, "#)(", "exceed the maximum number of nested parentheses/brackets (250)", 253)]
    [DataRow("", "a&&b", 300, "[a]", "exceed the maximum number of nested parentheses/brackets (250)", 249)]
    [DataRow("^", "[:alpha:]", 300, "", "exceed the maximum number of nested parentheses/brackets (250)", 250)]
    public void Translate_ClassesTooDeep_AreRefusedAfterAnErrorOfSyntax(string before, string middle, int closed, string after, string reason, int start)
    {
        string pattern = before + new string('[', 300) + middle + new string(']', closed) + after;

        RegexSyntaxException refusal = Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern));

        Assert.AreEqual(reason, refusal.Reason);
        Assert.AreEqual(start, refusal.Spans[0].Start.Value);
    }

    [TestMethod]
    public void Translate_NegatedClassesTooDeep_AreRefusedForTheirDepth()
    {
        string pattern = string.Concat(Enumerable.Repeat("[^", 300)) + "a" + new string(']', 300) + "[" + new string('[', 300) + "a" + new string(']', 301);

        StringAssert.StartsWith(Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern)).Reason, "exceed the maximum number");
    }

    [TestMethod]
    public void Translate_AMillionClassesInOneAnother_AreRefused()
    {
        string pattern = new string('[', 1_000_000) + "a" + new string(']', 1_000_000);

        StringAssert.StartsWith(Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate(pattern)).Reason, "exceed the maximum number");
    }

    [TestMethod]
    public void Translate_RepetitionsInVeryManyGroups_AreNotMovedOnceForEach()
    {
        const int Groups = 200_000;
        string pattern = new string('(', Groups) + "a" + string.Concat(Enumerable.Repeat(")**", Groups));

        Assert.AreEqual(pattern, RustRegexTranslator.Translate(pattern).ToString());
    }

    [TestMethod]
    public void Translate_RepeatedRepetitions_WritesNoMoreThan250()
    {
        string expected = RustRegexTranslator.Translate("a" + new string('*', 250)).ToString();

        Assert.AreEqual(expected, RustRegexTranslator.Translate("a" + new string('*', 100_000)).ToString());
        Assert.ThrowsExactly<RegexSyntaxException>(() => RustRegexTranslator.Translate("a" + new string('*', 300) + "{2,1}"));
    }

    [TestMethod]
    public void Translate_AnUnclosedGroup_LeavesItForDotNetToRefuseAtThePatternEnd()
    {
        TranslationBuffer translated = RustRegexTranslator.Translate("(?P<a>x)(");

        RegexParseException exception = Assert.ThrowsExactly<RegexParseException>(() => new Regex(translated.ToString()));
        Assert.AreEqual(9, translated.PatternOffset(exception.Offset, 9));
    }

    private static bool MatchesAfterTranslation(string pattern, string name) =>
        new Regex(RustRegexTranslator.Translate(pattern).ToString(), RegexOptions.CultureInvariant).IsMatch(name);
}
