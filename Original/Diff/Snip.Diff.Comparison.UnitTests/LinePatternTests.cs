using System.Text;

namespace Snip.Diff.Comparison;

[TestClass]
public sealed class LinePatternTests
{
    private static bool Matches(string pattern, string line, bool utf8 = false) =>
        LinePattern.Compile(pattern, utf8).Matches(Encoding.UTF8.GetBytes(line));

    [TestMethod]
    [DataRow("a.c", "xabcx\n", true)]
    [DataRow("a+", "a+", true)]
    [DataRow("a+", "aa", false)]
    [DataRow("^a\\+$", "aaa\n", true)]
    [DataRow("^ab\\?c$", "ac", true)]
    [DataRow("^a*$", "", true)]
    [DataRow("*a", "*a", true)]
    [DataRow("\\(*a\\)", "*a", true)]
    [DataRow("x\\|*b", "*b", true)]
    [DataRow("\\+a", "+a", true)]
    [DataRow("\\?a", "?a", true)]
    [DataRow("\\{2\\}", "{2}", true)]
    [DataRow("a{2}", "a{2}", true)]
    [DataRow("^a\\{2\\}$", "aa", true)]
    [DataRow("^a\\{2,\\}$", "aaaa", true)]
    [DataRow("^a\\{,3\\}$", "aaaa", false)]
    [DataRow("^a\\{1,2\\}$", "aa", true)]
    [DataRow("^a**$", "aa", true)]
    [DataRow("^a\\+\\?$", "", true)]
    [DataRow("^\\(ab\\)*$", "abab", true)]
    [DataRow("a^b$c", "a^b$c", true)]
    [DataRow("x\\|^y", "ab y", false)]
    [DataRow("x\\|^y", "yz", true)]
    [DataRow("a$\\|b", "a", true)]
    [DataRow("\\(a$\\)", "ba", true)]
    [DataRow("q\nz", "z", true)]
    [DataRow("a$\nz", "ab", false)]
    [DataRow("z\n^a", "ab", true)]
    [DataRow("\\`a", "ab", true)]
    [DataRow("b\\'", "ab\n", true)]
    [DataRow("\\ba\\b", "x a y", true)]
    [DataRow("\\Ba", "ba", true)]
    [DataRow("\\<a\\>", "x a y", true)]
    [DataRow("\\<a\\>", "xay", false)]
    [DataRow("^\\(a.\\)\\1$", "abab", true)]
    [DataRow("^\\w\\W\\s\\S$", "a- b", true)]
    [DataRow("\\d\\.", "d.", true)]
    [DataRow("^[abc]$", "b", true)]
    [DataRow("^[^a-c]$", "b", false)]
    [DataRow("^[]a-]*$", "]-a", true)]
    [DataRow("^[^]]$", "]", false)]
    [DataRow("[\\]", "\\", true)]
    [DataRow("^[[:alpha:][:digit:]]*$", "ab12", true)]
    [DataRow("^[[=a=][.b.]]*$", "ab", true)]
    [DataRow("^[[:alnum:][:blank:][:cntrl:][:graph:][:lower:][:print:][:punct:][:space:][:upper:][:xdigit:]]*$", "aZ 9\t!", true)]
    [DataRow("caf.$", "caf\u00e9", false)]
    [DataRow("caf\u00e9", "caf\u00e9", true)]
    [DataRow("", "x", true)]
    public void Matches_ReadsTheExpressionAsDiffDoes(string pattern, string line, bool expected) =>
        Assert.AreEqual(expected, Matches(pattern, line));

    [TestMethod]
    [DataRow("^caf.$", "caf\u00e9")]
    [DataRow("^[[:alpha:]]*$", "caf\u00e9")]
    [DataRow("^\\w*\\s$", "\u00e9\u2003")]
    [DataRow("^[[:alnum:][:blank:][:cntrl:][:graph:][:lower:][:print:][:punct:][:space:][:upper:][:xdigit:][:digit:]]*$", "\u00e9 !")]
    public void Matches_InAUtf8Locale_TakesCharacters(string pattern, string line) => Assert.IsTrue(Matches(pattern, line, utf8: true));

    [TestMethod]
    [DataRow("\\(", "Unmatched ( or \\(")]
    [DataRow("a\\)", "Unmatched ) or \\)")]
    [DataRow("a\\", "Trailing backslash")]
    [DataRow("[", "Invalid regular expression")]
    [DataRow("[^", "Invalid regular expression")]
    [DataRow("[a", "Unmatched [, [^, [:, [., or [=")]
    [DataRow("[[:alpha:]", "Unmatched [, [^, [:, [., or [=")]
    [DataRow("[[:alpha", "Unmatched [, [^, [:, [., or [=")]
    [DataRow("[a-", "Unmatched [, [^, [:, [., or [=")]
    [DataRow("[[:foo:]]", "Invalid character class name")]
    [DataRow("[[.ab.]]", "Invalid collation character")]
    [DataRow("[z-a]", "Invalid range end")]
    [DataRow("[a-[:digit:]]", "Invalid range end")]
    [DataRow("a\\{1", "Unmatched \\{")]
    [DataRow("a\\{x\\}", "Invalid content of \\{\\}")]
    [DataRow("a\\{\\}", "Invalid content of \\{\\}")]
    [DataRow("a\\{1,2,3\\}", "Invalid content of \\{\\}")]
    [DataRow("a\\{2,1\\}", "Invalid content of \\{\\}")]
    [DataRow("a\\{40000\\}", "Regular expression too big")]
    [DataRow("a\\{99999999999\\}", "Regular expression too big")]
    [DataRow("\\(a\\{30000\\}\\)\\{30000\\}", "Regular expression too big")]
    [DataRow("\\(a\\)\\2", "Invalid back reference")]
    [DataRow("\\(a\\1\\)", "Invalid back reference")]
    public void Compile_RefusesInDiffsWords(string pattern, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<FormatException>(() => LinePattern.Compile(pattern, utf8: false)).Message);

    [TestMethod]
    public void Compile_RefusesAnExpressionTooLongOrNestedTooDeep()
    {
        foreach (string pattern in new[]
        {
            new string('a', 10_001),
            string.Concat(Enumerable.Repeat("\\(", 201)),
            "a" + new string('*', 201),
        })
        {
            Assert.ThrowsExactly<FormatException>(() => LinePattern.Compile(pattern, utf8: false));
        }
    }
}
