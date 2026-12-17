using System.Text.RegularExpressions;
using Snip.Globset;

namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class NamePatternTests
{
    [TestMethod]
    [DataRow("main", "Main.RS", true)]
    [DataRow("Main", "Main.RS", true)]
    [DataRow("Main", "main.rs", false)]
    [DataRow("^lib\\.rs$", "lib.rs", true)]
    [DataRow("^lib\\.rs$", "xlib.rs", false)]
    [DataRow("zzz", "main.rs", false)]
    [DataRow("", "anything", true)]
    [DataRow("ABC|x", "x.rs", true)]
    [DataRow("(?i)abc", "ABC", true)]
    [DataRow("\\D", "ABC", true)]
    [DataRow("(?P<Name>abc)", "ABC", true)]
    public void IsMatch_RegexWithSmartCase_MatchesAnywhereInName(string pattern, string name, bool expected)
    {
        NamePattern namePattern = NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart);

        Assert.AreEqual(expected, namePattern.IsMatch(name));
        Assert.AreEqual(pattern, namePattern.Pattern);
    }

    [TestMethod]
    public void IsMatch_CaseSensitive_KeepsCaseOfLowercasePattern()
    {
        Assert.IsFalse(NamePattern.Create("main", PatternSyntax.Regex, CaseMode.Sensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    public void IsMatch_CaseInsensitive_IgnoresCaseOfUppercasePattern()
    {
        Assert.IsTrue(NamePattern.Create("MAIN", PatternSyntax.Regex, CaseMode.Insensitive).IsMatch("Main.RS"));
    }

    [TestMethod]
    [DataRow("*.rs", "Main.RS", true)]
    [DataRow("*.RS", "Main.RS", true)]
    [DataRow("*.RS", "main.rs", false)]
    [DataRow("main", "main.rs", false)]
    [DataRow("a*", "ABC", true)]
    [DataRow("A*", "a.d", false)]
    [DataRow("{a,x}.*", "x.rs", true)]
    public void IsMatch_Glob_MatchesWholeNameWithSmartCase(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Glob, CaseMode.Smart).IsMatch(name));
    }

    [TestMethod]
    public void Create_InvalidGlob_ThrowsGlobSyntaxException()
    {
        Assert.ThrowsExactly<GlobSyntaxException>(() => NamePattern.Create("[", PatternSyntax.Glob, CaseMode.Smart));
    }

    [TestMethod]
    [DataRow("a.b", "a.b", true)]
    [DataRow("a.b", "axb", false)]
    [DataRow("(", "x(y", true)]
    public void IsMatch_FixedString_MatchesLiteralText(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.FixedString, CaseMode.Smart).IsMatch(name));
    }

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
    public void IsMatch_RegexCrateSyntax_MatchesAsFdDoes(string pattern, string name, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Sensitive).IsMatch(name));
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
    public void Create_APatternTheRegexCrateRefuses_ThrowsItsReasonAndSpan(string pattern, string reason, int start, int length)
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual(reason, exception.Reason);
        Assert.AreEqual(new Range(start, start + length), exception.Spans[0]);
    }

    // Measured with the pinned fd 10.5.2 on Windows: a caret under each name.
    [TestMethod]
    [DataRow("(?<a>x)(?<a>y)", 3, 10)]
    [DataRow("(?P<a>x)(?P<a>y)", 4, 12)]
    [DataRow("(?<a>x)(?<b>y)(?P<a>z)", 3, 18)]
    public void Create_ADuplicateCaptureName_MarksBothNames(string pattern, int first, int second)
    {
        RegexSyntaxException exception = Assert.ThrowsExactly<RegexSyntaxException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual("duplicate capture group name", exception.Reason);
        CollectionAssert.AreEqual(new[] { new Range(first, first + 1), new Range(second, second + 1) }, exception.Spans.ToArray());
    }

    [TestMethod]
    [DataRow("(", RegexParseError.InsufficientClosingParentheses, 1)]
    [DataRow("(?P<a>x)(", RegexParseError.InsufficientClosingParentheses, 9)]
    [DataRow("\\x{41})", RegexParseError.InsufficientOpeningParentheses, 7)]
    [DataRow("\\pq", RegexParseError.UnrecognizedUnicodeProperty, 3)]
    [DataRow("[\\p{Foo}]", RegexParseError.UnrecognizedUnicodeProperty, 8)]
    [DataRow("\\p", RegexParseError.InvalidUnicodePropertyEscape, 2)]
    [DataRow("(?i", RegexParseError.InvalidGroupingConstruct, 3)]
    [DataRow("(?<", RegexParseError.InvalidGroupingConstruct, 3)]
    public void Create_ATranslationDotNetRefuses_ThrowsItsErrorAtThePatternOffset(string pattern, RegexParseError error, int offset)
    {
        RegexEngineException exception = Assert.ThrowsExactly<RegexEngineException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.AreEqual(error, exception.ParseError);
        Assert.AreEqual(offset, exception.PatternOffset);
        Assert.IsInstanceOfType<RegexParseException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("[a&&b]")]
    [DataRow("[a--b]")]
    [DataRow("[a~~b]")]
    [DataRow("[a[^b[^c]]]")]
    [DataRow("[^[^a][^b]]")]
    public void Create_AClassSetOperationNotYetTranslated_ThrowsFormatException(string pattern)
    {
        FormatException exception = Assert.ThrowsExactly<FormatException>(() => NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Smart));

        Assert.IsInstanceOfType<NotSupportedException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("abc", false)]
    [DataRow("aBc", true)]
    [DataRow("\\D\\W", false)]
    [DataRow("\\p{Lu}x", false)]
    [DataRow("\\p{Lu", false)]
    [DataRow("\\P{Lu}X", true)]
    [DataRow("\\p", false)]
    [DataRow("(?<Name>x)", false)]
    [DataRow("(?P<Name>x)Y", true)]
    [DataRow("(?<Name", false)]
    [DataRow("(?:A)", true)]
    [DataRow("(?U:a)", false)]
    [DataRow("(?iUR)a(?-U", false)]
    [DataRow("(?U)A", true)]
    [DataRow("\\x{41}", true)]
    [DataRow("\\x41b", true)]
    [DataRow("\\xAB", false)]
    [DataRow("\\u00e9\\U0001D400", true)]
    [DataRow("\\x{zz}a", false)]
    [DataRow("\\x", false)]
    [DataRow("\\", false)]
    public void HasUppercaseLiteral_CountsOnlyLiteralUppercaseLetters(string pattern, bool expected)
    {
        Assert.AreEqual(expected, NamePattern.HasUppercaseLiteral(pattern));
    }
}
