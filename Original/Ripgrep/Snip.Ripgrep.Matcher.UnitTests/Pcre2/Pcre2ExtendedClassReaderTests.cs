namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary><c>(?[...])</c>. Every expected match and error text was measured with rg 16.0.0.</summary>
[TestClass]
public sealed class Pcre2ExtendedClassReaderTests
{
    private const string Text = "aAbBkK\u212AsS\u017F \t_019-+&|^!()[]{}cxyz";

    private const string Nesting = "extended character class nesting is too deep";
    private const string Empty = "empty expression in extended character class";
    private const string Unexpected = "unexpected character in (?[...]) extended character class";
    private const string OperandExpected = "expected operand after operator in extended character class";
    private const string NoOperand = "unexpected operator in extended character class (no preceding operand)";
    private const string NoOperator = "unexpected expression in extended character class (no preceding operator)";
    private const string NoEnd = "terminating ] with no following closing parenthesis in (?[...]";
    private const string Unmatched = "unmatched closing parenthesis";
    private const string Missing = "missing closing parenthesis";

    private const string Fourteen = "((((((((((((((";
    private const string Closed = "))))))))))))))";

    /// <summary>What the pattern matches, one match after the other.</summary>
    private static string Matched(string options, string pattern) =>
        Pcre2Run.Of(options, pattern, Text).Replace("<", string.Empty, StringComparison.Ordinal).Replace(">", string.Empty, StringComparison.Ordinal);

    [TestMethod]
    [DataRow("(?[[a-c]])", "abc")]
    [DataRow("(?[ [a-c] + [x-z] ])", "abcxyz")]
    [DataRow("(?[\t[a]\t|\t[x] ])", "ax")]
    [DataRow("(?[[a-z]-[b]])", "akscxyz")]
    [DataRow("(?[[a-z]&[b]])", "b")]
    [DataRow("(?[[a-c]^[b-x]])", "aksx")]
    [DataRow("(?[!![a-c]])", "abc")]
    [DataRow("(?[([a-c])])", "abc")]
    [DataRow("(?[[a-c]+[x-z]&[y]])", "abcy")]
    [DataRow("(?[[y]&[x-z]+[a-c]])", "abcy")]
    [DataRow("(?[[a-z]-[a-c]-[x]])", "ksyz")]
    [DataRow("(?[[a-z]-([a-c]-[b])])", "bksxyz")]
    [DataRow("(?[![a]&[ab]])", "b")]
    [DataRow("(?[[a]+[b]&[c]^[a]])", "")]
    [DataRow("(?[[a]-[b]&[c]])", "a")]
    [DataRow("(?[!([a]+[b])&[a-c]])", "c")]
    [DataRow("(?[\\d])", "019")]
    [DataRow("(?[\\x61+\\x{62}+\\N{U+63}])", "abc")]
    [DataRow("(?[[:digit:]])", "019")]
    [DataRow("(?[[[:digit:]]-[0]])", "19")]
    [DataRow("(?[![:^digit:]])", "019")]
    [DataRow("(?[ [ a b ] ])", "ab")]
    [DataRow("(?[[]a]])", "a]")]
    [DataRow("(?[\\]+\\[+\\-+\\ ])", " -[]")]
    [DataRow("(?[\\b+\\1+\\cA+\\0+\\101])", "A")]
    [DataRow("(?[\\E\\d])", "019")]
    [DataRow("(?[\\Q\\E[a]\\Q\\E])", "a")]
    [DataRow("(?[[a]\\E])", "a")]
    [DataRow("(?[[a]])+", "a")]
    [DataRow("(?[[a]])(?[[A]])", "aA")]
    [DataRow("(?[\\P{L}&\\w])", "_019")]
    public void Find_ExtendedClass_MatchesWhatRgDoes(string pattern, string expected) => Assert.AreEqual(expected, Matched(string.Empty, pattern));

    [TestMethod]
    [DataRow("(?[[a]^[A]])", "")]
    [DataRow("(?[[a-b]-[A]])", "bB")]
    [DataRow("(?[[a]&[A]])", "aA")]
    [DataRow("(?[\\x41])", "aA")]
    [DataRow("(?[[k]])", "kK\u212A")]
    [DataRow("(?[![a]&![k]])", "bBsS\u017F \t_019-+&|^!()[]{}cxyz")]
    public void Find_ExtendedClassIgnoringCase_FoldsEachPartFirst(string pattern, string expected) => Assert.AreEqual(expected, Matched("-i", pattern));

    [TestMethod]
    [DataRow("-S", "(?[\\S&[a]])", "aA")]
    [DataRow("-S", "(?[[A]+\\x62])", "Ab")]
    [DataRow("--no-unicode", "(?[![a]&[ab]])", "b")]
    [DataRow("-w", "(?[\\d])", "")]
    public void Find_ExtendedClassWithOptions_MatchesWhatRgDoes(string options, string pattern, string expected) =>
        Assert.AreEqual(expected, Matched(options, pattern));

    [TestMethod]
    [DataRow("(?[])", 7, Empty)]
    [DataRow("(?[ ])", 8, Empty)]
    [DataRow("(?[\\E])", 9, Empty)]
    [DataRow("(?[()])", 8, Empty)]
    [DataRow("(?[a])", 7, Unexpected)]
    [DataRow("(?[.])", 7, Unexpected)]
    [DataRow("(?[:alpha:])", 7, Unexpected)]
    [DataRow("(?[\\Qa\\E])", 9, Unexpected)]
    [DataRow("(?[(?#x)[a]])", 8, Unexpected)]
    [DataRow("(?[[a]#]+[b]])", 10, Unexpected)]
    [DataRow("(?[[a]~[b]])", 10, Unexpected)]
    [DataRow("(?[[a]\\Qb\\E])", 12, Unexpected)]
    [DataRow("(?[[a] +\n[b]])", 12, Unexpected)]
    [DataRow("(?[[a]a", 10, Unexpected)]
    [DataRow("(?[+[a]])", 7, NoOperand)]
    [DataRow("(?[^[a]])", 7, NoOperand)]
    [DataRow("(?[[a]++[b]])", 11, NoOperand)]
    [DataRow("(?[[a]&&[b]])", 11, NoOperand)]
    [DataRow("(?[(+)])", 8, NoOperand)]
    [DataRow("(?[[a]+])", 11, OperandExpected)]
    [DataRow("(?[[a]+]x", 11, OperandExpected)]
    [DataRow("(?[!])", 8, OperandExpected)]
    [DataRow("(?[(!)])", 9, OperandExpected)]
    [DataRow("(?[([a]+)])", 12, OperandExpected)]
    [DataRow("(?[[a][b]])", 10, NoOperator)]
    [DataRow("(?[[a]![b]])", 10, NoOperator)]
    [DataRow("(?[[a]([b])])", 10, NoOperator)]
    [DataRow("(?[[a]\\d])", 11, NoOperator)]
    [DataRow("(?[[a]\\x41])", 13, NoOperator)]
    [DataRow("(?[[a][:alpha:]])", 18, NoOperator)]
    [DataRow("(?[[a][:foo:]", 16, NoOperator)]
    [DataRow("(?[\\d[=a=]+])", 13, NoOperator)]
    [DataRow("(?[([a])[b]])", 12, NoOperator)]
    [DataRow("(?[[a]][b])", 10, NoEnd)]
    [DataRow("(?[[a]] )", 10, NoEnd)]
    [DataRow("(?[[a]]+)", 10, NoEnd)]
    [DataRow("(?[[a]", 10, Unmatched)]
    [DataRow("(?[)", 7, Unmatched)]
    [DataRow("(?[!)", 8, Unmatched)]
    [DataRow("(?[[a]+)", 11, Unmatched)]
    [DataRow("(?[\\])", 9, Unmatched)]
    [DataRow("(?[[a]\\Q\\E", 14, Unmatched)]
    [DataRow("(?[([a]])", 10, Missing)]
    [DataRow("(?[(])", 7, Missing)]
    [DataRow("(?[[a]]", 11, Missing)]
    [DataRow("(?[[", 8, "missing terminating ] for character class")]
    [DataRow("(?[\\", 8, "missing terminating ] for character class")]
    [DataRow("(?[\\X])", 7, "escape sequence is invalid in character class")]
    [DataRow("(?[\\y])", 7, "unrecognized character follows \\")]
    [DataRow("(?[\\N])", 8, "\\N is not supported in a class")]
    [DataRow("(?[[=a=]])", 11, "POSIX collating elements are not supported")]
    [DataRow("(?[[:foo:]])", 13, "unknown POSIX class name")]
    [DataRow("(?[[a-z]-[c-a]])", 15, "range out of order in character class")]
    [DataRow("(?[[\\d-z]])", 10, "invalid range in character class")]
    public void Read_FaultyExtendedClass_IsRefusedAsRgRefusesIt(string pattern, int offset, string reason) =>
        Assert.AreEqual($"!{offset}: {reason}", Pcre2Run.Of(string.Empty, pattern, "a"));

    [TestMethod]
    [DataRow("(?[" + Fourteen + "\\d" + Closed + "])", "1")]
    [DataRow("(?[" + Fourteen + "[:digit:]" + Closed + "])", "1")]
    [DataRow("(?[" + Fourteen + "([a]" + Closed + ")])", "!21: " + Nesting)]
    [DataRow("(?[" + Fourteen + "[a]" + Closed + "])", "!21: " + Nesting)]
    [DataRow("(?[" + Fourteen + "!!(", "!23: " + Nesting)]
    public void Read_DeeplyNested_IsTakenAsFarAsRgTakesIt(string pattern, string expected) =>
        Assert.AreEqual(expected.StartsWith('!') ? expected : $"<{expected}>", Pcre2Run.Of(string.Empty, pattern, "1"));

    [TestMethod]
    [DataRow("(?<=(?[\\d]))b", "<b>")]
    [DataRow("(?<=(?[!\\d]))1", "<1>")]
    [DataRow("(?<=(?[\\d+\\w-\\s]))b", "<b>")]
    [DataRow("(?<=(?[[:alpha:]]))1", "<1>")]
    [DataRow("(?<=(?=(?[[a]])).)1", "<1>")]
    [DataRow("(?<=(?[[a]]))1", "!3: length of lookbehind assertion is not limited")]
    [DataRow("(?<=(?[(\\d)]))b", "!3: length of lookbehind assertion is not limited")]
    [DataRow("(?<=(?[\\d+[a]]))b", "!3: length of lookbehind assertion is not limited")]
    [DataRow("(?<=(?[[a]]){0})1", "!3: length of lookbehind assertion is not limited")]
    [DataRow("((?[[a]]))(?<=\\1)1", "!13: length of lookbehind assertion is not limited")]
    public void Find_ExtendedClassInALookBehind_IsRefusedWhereRgRefusesIt(string pattern, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(string.Empty, pattern, "a1b2"));

    [TestMethod]
    public void Read_ManyNegations_AreTakenTogether()
    {
        string pattern = "(?[" + new string('!', 100_001) + "[a]])";

        Assert.AreEqual("<b>", Pcre2Run.Of(string.Empty, pattern, "ab"));
    }

    [TestMethod]
    public void Read_SetsTooLargeTogether_AreRefused()
    {
        string pattern = "(?[\\w" + string.Concat(Enumerable.Repeat("+[a]", 6_000)) + "])";

        Assert.Contains("snip search does not support extended character classes this large", Pcre2Run.Of(string.Empty, pattern, "a"));
    }
}
