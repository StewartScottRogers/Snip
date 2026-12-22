namespace Snip.Miller.Formats.Abstractions;

/// <summary>Messages measured with mlr 6.24.0: <c>mlr --idkvp --ifs-regex PATTERN cat</c>.</summary>
[TestClass]
public sealed class GoRegexTests
{
    [TestMethod]
    [DataRow(@"((a)", @"missing closing ): `((a)`")]
    [DataRow(@"(*)", @"missing argument to repetition operator: `*`")]
    [DataRow(@"(+", @"missing argument to repetition operator: `+`")]
    [DataRow(@"(?!a)", @"invalid or unsupported Perl syntax: `(?!`")]
    [DataRow(@"(?", @"invalid or unsupported Perl syntax: `(?`")]
    [DataRow(@"(?#c)", @"invalid or unsupported Perl syntax: `(?#`")]
    [DataRow(@"(?'n'a)", @"invalid or unsupported Perl syntax: `(?'`")]
    [DataRow(@"(?)*", @"missing argument to repetition operator: `*`")]
    [DataRow(@"(?-)", @"invalid or unsupported Perl syntax: `(?-)`")]
    [DataRow(@"(?:a", @"missing closing ): `(?:a`")]
    [DataRow(@"(?:a))", @"unexpected ): `(?:a))`")]
    [DataRow(@"(?<!a)", @"invalid named capture: `(?<!a)`")]
    [DataRow(@"(?<", @"invalid or unsupported Perl syntax: `(?<`")]
    [DataRow(@"(?<)", @"invalid named capture: `(?<)`")]
    [DataRow(@"(?<=a)", @"invalid named capture: `(?<=a)`")]
    [DataRow(@"(?<n", @"invalid named capture: `(?<n`")]
    [DataRow(@"(?=a)", @"invalid or unsupported Perl syntax: `(?=`")]
    [DataRow(@"(?>a)", @"invalid or unsupported Perl syntax: `(?>`")]
    [DataRow(@"(?P", @"invalid or unsupported Perl syntax: `(?P`")]
    [DataRow(@"(?P<", @"invalid or unsupported Perl syntax: `(?P`")]
    [DataRow(@"(?P<>a)", @"invalid named capture: `(?P<>`")]
    [DataRow(@"(?P<n", @"invalid named capture: `(?P<n`")]
    [DataRow(@"(?P<n-x>a)", @"invalid named capture: `(?P<n-x>`")]
    [DataRow(@"(?P<n>a", @"missing closing ): `(?P<n>a`")]
    [DataRow(@"(?P=x)", @"invalid or unsupported Perl syntax: `(?P`")]
    [DataRow(@"(?P>a)", @"invalid or unsupported Perl syntax: `(?P`")]
    [DataRow(@"(?i", @"invalid or unsupported Perl syntax: `(?i`")]
    [DataRow(@"(?i)*", @"missing argument to repetition operator: `*`")]
    [DataRow(@"(?i)a)", @"unexpected ): `(?i)a)`")]
    [DataRow(@"(?i-", @"invalid or unsupported Perl syntax: `(?i-`")]
    [DataRow(@"(?i-)", @"invalid or unsupported Perl syntax: `(?i-)`")]
    [DataRow(@"(?i-:a)", @"invalid or unsupported Perl syntax: `(?i-:`")]
    [DataRow(@"(?i-s-m)a", @"invalid or unsupported Perl syntax: `(?i-s-`")]
    [DataRow(@"(?ix:a)", @"invalid or unsupported Perl syntax: `(?ix`")]
    [DataRow(@"(?n)a", @"invalid or unsupported Perl syntax: `(?n`")]
    [DataRow(@"(?x)a", @"invalid or unsupported Perl syntax: `(?x`")]
    [DataRow(@"(a)\1", @"invalid escape sequence: `\1`")]
    [DataRow(@"(a{1000,}){2}", @"invalid repeat count: `{2}`")]
    [DataRow(@"(a{100}){100}", @"invalid repeat count: `{100}`")]
    [DataRow(@"(a{100}){100}?", @"invalid repeat count: `{100}?`")]
    [DataRow(@"(a{2}){501}", @"invalid repeat count: `{501}`")]
    [DataRow(@"(a|b", @"missing closing ): `(a|b`")]
    [DataRow(@")(", @"unexpected ): `)(`")]
    [DataRow(@"**", @"missing argument to repetition operator: `*`")]
    [DataRow(@"[[:]a:]", @"invalid character class range: `[:]a:]`")]
    [DataRow(@"[[:foo:]]", @"invalid character class range: `[:foo:]`")]
    [DataRow(@"[\", @"trailing backslash at end of expression: ``")]
    [DataRow(@"[\b]", @"invalid escape sequence: `\b`")]
    [DataRow(@"[\p{Fo]", @"invalid character class range: `\p{Fo]`")]
    [DataRow(@"[\p{Foo}]", @"invalid character class range: `\p{Foo}`")]
    [DataRow(@"[\x41-\x{40}]", @"invalid character class range: `\x41-\x{40}`")]
    [DataRow(@"[\y]", @"invalid escape sequence: `\y`")]
    [DataRow(@"[]", @"missing closing ]: `[]`")]
    [DataRow(@"[^", @"missing closing ]: `[^`")]
    [DataRow(@"[a", @"missing closing ]: `[a`")]
    [DataRow(@"[a-", @"missing closing ]: `[a-`")]
    [DataRow(@"[a-\", @"trailing backslash at end of expression: ``")]
    [DataRow(@"[a-\d]", @"invalid escape sequence: `\d`")]
    [DataRow(@"[b[", @"missing closing ]: `[b[`")]
    [DataRow(@"[z-a]", @"invalid character class range: `z-a`")]
    [DataRow(@"[é-a]", @"invalid character class range: `é-a`")]
    [DataRow(@"\", @"trailing backslash at end of expression: ``")]
    [DataRow(@"\1", @"invalid escape sequence: `\1`")]
    [DataRow(@"\8", @"invalid escape sequence: `\8`")]
    [DataRow(@"\C", @"invalid escape sequence: `\C`")]
    [DataRow(@"\E", @"invalid escape sequence: `\E`")]
    [DataRow(@"\G", @"invalid escape sequence: `\G`")]
    [DataRow(@"\Q\E*", @"missing argument to repetition operator: `*`")]
    [DataRow(@"\Qab\E**", @"invalid nested repetition operator: `**`")]
    [DataRow(@"\Z", @"invalid escape sequence: `\Z`")]
    [DataRow(@"\p", @"invalid character class range: `\p`")]
    [DataRow(@"\pQ", @"invalid character class range: `\pQ`")]
    [DataRow(@"\p^", @"invalid character class range: `\p^`")]
    [DataRow(@"\p{Fo", @"invalid character class range: `\p{Fo`")]
    [DataRow(@"\p{Foo}", @"invalid character class range: `\p{Foo}`")]
    [DataRow(@"\p{Old Italic}", @"invalid character class range: `\p{Old Italic}`")]
    [DataRow(@"\p{Zzzz}", @"invalid character class range: `\p{Zzzz}`")]
    [DataRow(@"\p{old-italic}", @"invalid character class range: `\p{old-italic}`")]
    [DataRow(@"\p{}", @"invalid character class range: `\p{}`")]
    [DataRow(@"\pé", @"invalid character class range: `\pé`")]
    [DataRow(@"\x", @"invalid escape sequence: `\x`")]
    [DataRow(@"\x1", @"invalid escape sequence: `\x1`")]
    [DataRow(@"\x1g", @"invalid escape sequence: `\x1g`")]
    [DataRow(@"\x{", @"invalid escape sequence: `\x{`")]
    [DataRow(@"\x{110000}", @"invalid escape sequence: `\x{110000`")]
    [DataRow(@"\x{41", @"invalid escape sequence: `\x{41`")]
    [DataRow(@"\x{zz}", @"invalid escape sequence: `\x{z`")]
    [DataRow(@"\x{}", @"invalid escape sequence: `\x{}`")]
    [DataRow(@"\y", @"invalid escape sequence: `\y`")]
    [DataRow(@"\é", @"invalid escape sequence: `\é`")]
    [DataRow(@"a)b", @"unexpected ): `a)b`")]
    [DataRow(@"a**", @"invalid nested repetition operator: `**`")]
    [DataRow(@"a**b", @"invalid nested repetition operator: `**`")]
    [DataRow(@"a*+", @"invalid nested repetition operator: `*+`")]
    [DataRow(@"a*+b", @"invalid nested repetition operator: `*+`")]
    [DataRow(@"a*??", @"invalid nested repetition operator: `*??`")]
    [DataRow(@"a++", @"invalid nested repetition operator: `++`")]
    [DataRow(@"a+?*", @"invalid nested repetition operator: `+?*`")]
    [DataRow(@"a\", @"trailing backslash at end of expression: ``")]
    [DataRow(@"a{1001,}", @"invalid repeat count: `{1001,}`")]
    [DataRow(@"a{1001}", @"invalid repeat count: `{1001}`")]
    [DataRow(@"a{1,1001}", @"invalid repeat count: `{1,1001}`")]
    [DataRow(@"[\v-\a]", @"invalid character class range: `\v-\a`")]
    [DataRow(@"a{2,1}", @"invalid repeat count: `{2,1}`")]
    [DataRow(@"a{2,1}?", @"invalid repeat count: `{2,1}`")]
    [DataRow(@"a{2}*", @"invalid nested repetition operator: `{2}*`")]
    [DataRow(@"a{2}?{3}", @"invalid nested repetition operator: `{2}?{3}`")]
    [DataRow(@"a{2}{3}", @"invalid nested repetition operator: `{2}{3}`")]
    [DataRow(@"a{2}{3}?x", @"invalid nested repetition operator: `{2}{3}?`")]
    [DataRow(@"a{99999999999}", @"invalid repeat count: `{99999999999}`")]
    [DataRow(@"a|*", @"missing argument to repetition operator: `*`")]
    [DataRow(@"x[a[b", @"missing closing ]: `[a[b`")]
    [DataRow(@"{2}", @"missing argument to repetition operator: `{2}`")]
    [DataRow(@"|*", @"missing argument to repetition operator: `*`")]
    public void Compile_PatternGoRefuses_ThrowsGoMessage(string pattern, string expected)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(pattern));

        Assert.AreEqual("mlr: error parsing regexp: " + expected, exception.Message);
    }

    [TestMethod]
    [DataRow("(", 1000, "a", ")", "expression nests too deeply")]
    [DataRow("(", 1000, "", ")", "expression nests too deeply")]
    [DataRow("a(", 500, "b", ")", "expression nests too deeply")]
    [DataRow("(", 1001, "", "", "missing closing )")]
    public void Compile_DeepPattern_QuotesTheWholePattern(string open, int depth, string inside, string close, string expected)
    {
        string pattern = Repeated(open, depth) + inside + Repeated(close, depth);

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(pattern));

        Assert.AreEqual($"mlr: error parsing regexp: {expected}: `{pattern}`", exception.Message);
    }

    [TestMethod]
    [DataRow("(", 3356, "x", "){1000}")]
    [DataRow("(", 3354, @"\pL", "){1000}")]
    [DataRow("(", 3352, @"\pL", "*){1000}")]
    [DataRow("(", 3353, @"\pL", "+){1000}")]
    [DataRow("(()", 3351, @"\pL", "){1000}")]
    [DataRow("((?:a|", 3351, @"\pL", ")*){1000}")]
    public void Compile_LargePattern_QuotesTheWholePattern(string before, int count, string repeated, string after)
    {
        string pattern = before + Repeated(repeated, count) + after;

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(pattern));

        Assert.AreEqual($"mlr: error parsing regexp: expression too large: `{pattern}`", exception.Message);
    }

    [TestMethod]
    public void Compile_PatternOnlyDotNetRefuses_ThrowsWithPrefix()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(@"\p{Greek}"));

        Assert.StartsWith("mlr: error parsing regexp: ", exception.Message);
        Assert.IsInstanceOfType<System.Text.RegularExpressions.RegexParseException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("a=1", "x*", -1, "a|=|1")]
    [DataRow("baaa", "a*", -1, "b|")]
    [DataRow("  a  ", "[ \t]+", -1, "|a|")]
    [DataRow("a=1", "x*", 2, "a|=1")]
    [DataRow("abc", "x", -1, "abc")]
    [DataRow("a,b,c", ",", 2, "a|b,c")]
    public void Split_Text_SplitsAsGoDoes(string text, string pattern, int limit, string expected)
    {
        List<string> pieces = GoRegex.Split(GoRegex.Compile(pattern), text, limit);

        Assert.AreEqual(expected, string.Join("|", pieces));
    }

    private static string Repeated(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
