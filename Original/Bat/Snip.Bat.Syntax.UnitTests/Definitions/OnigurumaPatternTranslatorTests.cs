using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

[TestClass]
public sealed class OnigurumaPatternTranslatorTests
{
    private static Regex Compile(string onigurumaPattern) => new SyntaxRegex(onigurumaPattern).Regex;

    private static string WholeMatch(string onigurumaPattern, string text) => Compile(onigurumaPattern).Match(text).Value;

    [TestMethod]
    public void Translate_HexDigitEscape_MatchesHexDigitsOnly()
    {
        Assert.AreEqual("[0-9a-fA-F]+", OnigurumaPatternTranslator.Translate(@"\h+"));
        Assert.AreEqual("09afAF", WholeMatch(@"\h+", "09afAFg"));
        Assert.AreEqual("gz", WholeMatch(@"\H+", "gz09"));
        Assert.AreEqual("ab_9", WholeMatch(@"[\h_]+", "ab_9g"));
    }

    [TestMethod]
    public void Translate_NonHexDigitEscapeInsideClass_IsCopiedUnchanged()
    {
        Assert.AreEqual(@"[\H]", OnigurumaPatternTranslator.Translate(@"[\H]"));
    }

    [TestMethod]
    public void Translate_PropertyNames_MatchTheirClasses()
    {
        Assert.AreEqual(@"[\p{L}\p{M}]", OnigurumaPatternTranslator.Translate(@"\p{Alpha}"));
        Assert.AreEqual("é", WholeMatch(@"\p{Alpha}", "1é"));
        Assert.AreEqual("12", WholeMatch(@"\P{Alpha}+", "12é"));
        Assert.AreEqual("ab", WholeMatch(@"\p{^Digit}+", "ab12"));
        Assert.AreEqual("12", WholeMatch(@"\P{^Digit}+", "ab12"));
        Assert.AreEqual("AB", WholeMatch(@"\p{Lu}+", "aAB"));
        Assert.AreEqual("A1", WholeMatch(@"\p{ Up-per_ }?\p{Alnum}", "A1"));
        Assert.AreEqual("x1", WholeMatch(@"[\p{Digit}x]+", "ax1"));
        Assert.AreEqual("ab", WholeMatch(@"[\P{Digit}]+", "ab1"));
        Assert.AreEqual("AB", WholeMatch(@"[\P{Ll}]+", "abAB"));
    }

    [TestMethod]
    public void Translate_NegatedPropertyWithoutSingleNetEscapeInsideClass_IsCopiedUnchanged()
    {
        Assert.AreEqual(@"[\P{Alpha}]", OnigurumaPatternTranslator.Translate(@"[\P{Alpha}]"));
    }

    [TestMethod]
    public void Translate_PosixBrackets_MatchTheirClasses()
    {
        Assert.AreEqual(@"[\p{L}_]", OnigurumaPatternTranslator.Translate("[[:alpha:]_]"));
        Assert.AreEqual(@"[\p{L}\p{N}]", OnigurumaPatternTranslator.Translate("[[:alnum:]]"));
        Assert.AreEqual(@"[\p{Nd}]", OnigurumaPatternTranslator.Translate("[[:digit:]]"));
        Assert.AreEqual("a_b", WholeMatch("[[:alpha:]_]+", "1a_b"));
        Assert.AreEqual("ab", WholeMatch("[[:^digit:]]+", "ab12"));
        Assert.AreEqual(" \t", WholeMatch("[[:blank:]]+", "a \t"));
        Assert.AreEqual("[[:^alpha:]]", OnigurumaPatternTranslator.Translate("[[:^alpha:]]"));
    }

    [TestMethod]
    [DataRow(@"[^[ \t,=\[</:|]]+", @"[^ \t,=\[</:|]+")]
    [DataRow("[x[-+]y]", @"[x\-+y]")]
    [DataRow("[[a-z]-[0-9]]", @"[a-z\-0-9]")]
    [DataRow("[[+-]a]", @"[+\-a]")]
    [DataRow("[]a]", @"[\]a]")]
    [DataRow("[[x]", "[x")]
    public void Translate_NestedClass_IsMergedIntoTheOneAroundIt(string pattern, string expected)
    {
        Assert.AreEqual(expected, OnigurumaPatternTranslator.Translate(pattern));
    }

    [TestMethod]
    [DataRow("[a-z&&[^aeiou]]+", "aebcd", "bcd")]
    [DataRow("[a-z&&[^aeiou]&&[^x]]+", "xbcx", "bc")]
    [DataRow("[^a-c&&[b-d]]+", "bad", "ad")]
    [DataRow("[a[^b]]+", "bca", "ca")]
    [DataRow("[^a[^b]]+", "abbc", "bb")]
    [DataRow("[[^a-z][x&&[a-z]]]+", "ab1x2", "1x2")]
    public void Translate_IntersectedAndNegatedNestedClasses_MatchTheSameCharacters(string pattern, string text, string expected)
    {
        Assert.AreEqual(expected, WholeMatch(pattern, text));
    }

    [TestMethod]
    [DataRow(@"[a-z\x{10000}-\x{EFFFF}]+", "Aa😀b", "a😀b")]
    [DataRow(@"[\x{80}-\x{10FFFF}]+", "aé😀b", "é😀")]
    [DataRow(@"[\x{1F600}-\x{1F64F}]+", "🌍😀😁", "😀😁")]
    [DataRow(@"[\x{1F3FF}-\x{1F600}]+", "🏿😀😁", "🏿😀")]
    [DataRow(@"[\x{10FFF}-\x{11000}]+", "x\U00010FFF\U00011000", "\U00010FFF\U00011000")]
    [DataRow("[😀x]+", "ax😀😁", "x😀")]
    [DataRow("[^😀x]+", "😀a😁x", "a😁")]
    public void Translate_ClassPastTheFirstPlane_MatchesWholeCharacters(string pattern, string text, string expected)
    {
        Assert.AreEqual(expected, WholeMatch(pattern, text));
    }

    [TestMethod]
    public void Translate_RecursiveParentheses_MatchesABalancedPair()
    {
        Assert.AreEqual("(a(b)(c(d))) =>", WholeMatch(@"(\((?>(?>[^()]+)|\g<-1>)*\))\s*(=>)", "f((a(b)(c(d))) => 1"));
    }

    [TestMethod]
    [DataRow(@"u([0-9a-f]){1,2}|v\g<1>+", "xvab", "vab")]
    [DataRow(@"(?x)(?<two> [a-b] ) (c) \g<-1> \g<two> \k<two>", "accbb", "accbb")]
    [DataRow(@"\g<+1>-(a|b)\1", "a-bb", "a-bb")]
    [DataRow(@"(a)\g'1'(b)(?:c)[(](?i)(?#(x)d", "aabc(D", "aabc(D")]
    [DataRow(@"x(?:\(\g<0>\))?", "x(x(x))", "x(x(x))")]
    [DataRow(@"(<(?:a|\g<1>)*>)", "<a<a><<>a>>", "<a<a><<>a>>")]
    [DataRow(@"\\g(a)", @"\ga", @"\ga")]
    public void Translate_SubexpressionCalls_MatchTheGroupAgain(string pattern, string text, string expected)
    {
        Assert.AreEqual(expected, WholeMatch(pattern, text));
    }

    [TestMethod]
    public void Translate_SubexpressionCall_CapturesIntoTheGroupItCalls()
    {
        Match match = Compile(@"(a|b)-\g<1>").Match("a-b");

        Assert.AreEqual("b", match.Groups[1].Value);
        Assert.HasCount(2, match.Groups);
    }

    [TestMethod]
    public void Translate_CallWithAnUnopenedParenthesis_IsRefusedByNet()
    {
        Assert.AreEqual("(?<1>a)(?<1>a))", OnigurumaPatternTranslator.Translate(@"(a)\g<1>)"));
    }

    [TestMethod]
    public void Translate_RecursiveCall_IsWrittenOutToABoundedDepth()
    {
        string pattern = @"(<\g<1>?>)";
        int depth = OnigurumaSubexpressionCalls.DeepestCall + 1;

        Assert.AreEqual(2 * depth, WholeMatch(pattern, new string('<', depth) + new string('>', depth)).Length);
        Assert.IsFalse(Compile("^" + pattern + "$").IsMatch(new string('<', depth + 1) + new string('>', depth + 1)));
    }

    [TestMethod]
    public void Translate_GroupThatCallsItselfTwice_StopsAtTheLengthLimit()
    {
        string translated = OnigurumaPatternTranslator.Translate(@"(<\g<1>?\g<1>?>)");

        Assert.IsLessThan(2 * OnigurumaSubexpressionCalls.LongestPattern, translated.Length);
        Assert.AreEqual("<<><>>", WholeMatch(@"(<\g<1>?\g<1>?>)", "<<><>>"));
    }

    [TestMethod]
    [DataRow("(?:ab)*{2}c", "ababc", "ababc")]
    [DataRow("a+*b", "aab", "aab")]
    [DataRow("a+?*b", "aab", "aab")]
    public void Translate_QuantifierAfterAQuantifier_RepeatsTheQuantifiedPart(string pattern, string text, string expected)
    {
        Assert.AreEqual(expected, WholeMatch(pattern, text));
    }

    [TestMethod]
    public void Translate_PrintAndGraph_MatchVisibleCharacters()
    {
        Assert.AreEqual("a é-1", WholeMatch(@"\p{Print}+", "\ta é-1\n"));
        Assert.AreEqual("aé-1", WholeMatch(@"\p{Graph}+", " aé-1 "));
        Assert.AreEqual("\n\t", WholeMatch(@"[\P{Print}]+", "a\n\ta"));
        Assert.AreEqual(" \n", WholeMatch(@"[\P{Graph}]+", "a \na"));
    }

    [TestMethod]
    public void Translate_EscapedLetterWithoutAMeaning_IsTheLetter()
    {
        Assert.AreEqual("o{7", WholeMatch(@"\o{[0-7]+", "o{7"));
        Assert.AreEqual(@"\o{17}", OnigurumaPatternTranslator.Translate(@"\o{17}"));
        Assert.AreEqual("a_", WholeMatch(@"a\_?", "a_"));
    }

    [TestMethod]
    public void Translate_BracedHexCodePoint_MatchesTheCharacter()
    {
        Assert.AreEqual(@"\u263A", OnigurumaPatternTranslator.Translate(@"\x{263a}"));
        Assert.AreEqual("\u263A", WholeMatch(@"\x{263A}", "a\u263A"));
        Assert.AreEqual(@"(?:\uD83D\uDE00)", OnigurumaPatternTranslator.Translate(@"\x{1F600}"));
        Assert.AreEqual("\U0001F600\U0001F600", WholeMatch(@"\x{1F600}+", "\U0001F600\U0001F600"));
        Assert.AreEqual("AA", WholeMatch(@"\x41+", "AA"));
    }

    [TestMethod]
    public void Translate_PossessiveQuantifiers_BecomeAtomicGroups()
    {
        Assert.AreEqual("(?>a*)a", OnigurumaPatternTranslator.Translate("a*+a"));
        Assert.IsFalse(Compile("a*+a").IsMatch("aaa"));
        Assert.IsFalse(Compile("a++a").IsMatch("aaa"));
        Assert.IsFalse(Compile("a?+a").IsMatch("a"));
        Assert.IsFalse(Compile("(ab)++ab").IsMatch("abab"));
        Assert.IsFalse(Compile("[ab]*+b").IsMatch("abab"));
        Assert.IsFalse(Compile(@"\d++1").IsMatch("11"));
        Assert.AreEqual("(?x)(?>a *)b", OnigurumaPatternTranslator.Translate("(?x)a *+b"));
    }

    [TestMethod]
    public void Translate_LazyQuantifiers_AreCopied()
    {
        Assert.AreEqual("a+?", OnigurumaPatternTranslator.Translate("a+?"));
        Assert.AreEqual("a", WholeMatch("a+?", "aaa"));
        Assert.AreEqual("a", WholeMatch("a{1,2}?", "aaa"));
    }

    [TestMethod]
    public void Translate_RubyIntervals_MatchAsOnigurumaReadsThem()
    {
        Assert.AreEqual("a{0,2}", OnigurumaPatternTranslator.Translate("a{,2}"));
        Assert.AreEqual("aa", WholeMatch("a{,2}", "aaa"));
        Assert.AreEqual("(?:a{2})+", OnigurumaPatternTranslator.Translate("a{2}+"));
        Assert.AreEqual("aaaa", WholeMatch("a{2}+", "aaaaa"));
        Assert.AreEqual("(?:a{2})?b", OnigurumaPatternTranslator.Translate("a{2}?b"));
        Assert.AreEqual("b", WholeMatch("a{2}?b", "ab"));
        Assert.AreEqual("aaa", WholeMatch("a{1,2}+", "aaa"));
        Assert.AreEqual("a{,}", OnigurumaPatternTranslator.Translate("a{,}"));
        Assert.AreEqual("a{b", WholeMatch("a{b", "a{b"));
    }

    [TestMethod]
    public void Translate_RubyMultilineOption_BecomesSingleline()
    {
        Assert.AreEqual("(?s).", OnigurumaPatternTranslator.Translate("(?m)."));
        Assert.AreEqual("\n", WholeMatch("(?m).", "\n"));
        Assert.AreEqual("(?i-s:a)", OnigurumaPatternTranslator.Translate("(?i-m:a)"));
        Assert.AreEqual("(?#m (x)a", OnigurumaPatternTranslator.Translate("(?#m (x)a"));
    }

    [TestMethod]
    public void Translate_ExtendedMode_CopiesCommentsWithoutReadingThem()
    {
        string pattern = "(?x) a+ # a comment with ( and [\n b";

        Assert.AreEqual(pattern, OnigurumaPatternTranslator.Translate(pattern));
        Assert.AreEqual("aab", WholeMatch(pattern, "aab"));
        Assert.AreEqual("(?x)a # c", OnigurumaPatternTranslator.Translate("(?x)a # c"));
        Assert.AreEqual("#", WholeMatch("(?x)(?-x)#", "#"));
        Assert.AreEqual("a#", WholeMatch("(?x:a)#", "a#"));
    }

    [TestMethod]
    public void Translate_ConstructsBothEnginesShare_AreCopied()
    {
        Assert.AreEqual(@"\Aa\z", OnigurumaPatternTranslator.Translate(@"\Aa\z"));
        Assert.IsFalse(Compile(@"a\z").IsMatch("a\n"));
        Assert.IsTrue(Compile(@"a\Z").IsMatch("a\n"));
        Assert.AreEqual("abab", WholeMatch(@"(?<name>ab)\k<name>", "abab"));
        Assert.AreEqual("]a", WholeMatch("[]a]+", "]a"));
        Assert.AreEqual("b", WholeMatch("[^]a]", "]ab"));
        Assert.AreEqual("a", WholeMatch("(?=a)a(?<=a)", "a"));
        Assert.AreEqual(@"a\", OnigurumaPatternTranslator.Translate(@"a\"));
        Assert.AreEqual("[ab", OnigurumaPatternTranslator.Translate("[ab"));
        Assert.AreEqual(")*+", OnigurumaPatternTranslator.Translate(")*+"));
    }

    [TestMethod]
    public void Regex_DollarAndCaret_MatchAtEveryLineBreakAsInOniguruma()
    {
        Assert.AreEqual(2, Compile("^b$").Matches("b\nb").Count);
    }

    [TestMethod]
    public void Translate_NullPattern_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OnigurumaPatternTranslator.Translate(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxRegex(null!));
    }
}
