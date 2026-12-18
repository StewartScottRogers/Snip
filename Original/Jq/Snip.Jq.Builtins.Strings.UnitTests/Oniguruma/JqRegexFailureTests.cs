namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>
/// Patterns Oniguruma refuses, with jq-1.8.2's measured <c>Regex failure</c> message, and the few constructs snip
/// cannot translate (ADR-0147), which it refuses with a message naming itself.
/// </summary>
[TestClass]
public sealed class JqRegexFailureTests
{
    [TestMethod]
    [DataRow("(", "end pattern with unmatched parenthesis")]
    [DataRow(")", "unmatched close parenthesis")]
    [DataRow("a)", "unmatched close parenthesis")]
    [DataRow("[", "premature end of char-class")]
    [DataRow("[[:alpha:]", "premature end of char-class")]
    [DataRow("[b-a]", "empty range in char class")]
    [DataRow("\\", "end pattern at escape")]
    [DataRow("[\\", "end pattern at escape")]
    [DataRow("[a\\", "end pattern at escape")]
    [DataRow("*", "target of repeat operator is not specified")]
    [DataRow("a|*", "target of repeat operator is not specified")]
    [DataRow("+a", "target of repeat operator is not specified")]
    [DataRow("{1}", "target of repeat operator is not specified")]
    [DataRow("a{3,2}", "upper is smaller than lower in repeat range")]
    [DataRow("a{99999999}", "too big number for repeat range")]
    [DataRow("a{1,99999999}", "too big number for repeat range")]
    [DataRow("x{100001}", "too big number for repeat range")]
    [DataRow("\\k<m>", "undefined name <m> reference")]
    [DataRow("(?<a>x)\\k<a", "invalid group name <a>")]
    [DataRow("\\1", "invalid backref number/name")]
    [DataRow("(?(1)a|b)", "invalid backref number/name")]
    [DataRow("\\p{Foo}", "invalid character property name {Foo}")]
    [DataRow("\\p{L", "end pattern with unmatched parenthesis")]
    [DataRow("(?z)", "undefined group option")]
    [DataRow("(?P<n>a)", "undefined group option")]
    [DataRow("(?i!a)", "undefined group option")]
    [DataRow("(?", "end pattern in group")]
    [DataRow("(?#x", "end pattern in group")]
    [DataRow("(?i", "end pattern in group")]
    [DataRow("(?i-", "end pattern in group")]
    [DataRow("(?<", "end pattern with unmatched parenthesis")]
    [DataRow("(?<a", "invalid group name <a>")]
    [DataRow("(?<>a)", "group name is empty")]
    [DataRow("(?<1>a)", "invalid group name <1>")]
    [DataRow("(?<1n>a)", "invalid group name <1n>")]
    [DataRow("[[:foo:]]", "invalid POSIX bracket type")]
    [DataRow("[a-\\d]", "char-class value at end of range")]
    [DataRow("\\c", "end pattern at control")]
    [DataRow("(?=a)*", "target of repeat operator is invalid")]
    [DataRow("\\b+", "target of repeat operator is invalid")]
    [DataRow("^*", "target of repeat operator is invalid")]
    [DataRow("$+", "target of repeat operator is invalid")]
    [DataRow("\\x{123456789}", "too long wide-char value")]
    public void Of_PatternOnigurumaRefuses_GivesJqsMessage(string pattern, string message)
    {
        Assert.AreEqual("E:Regex failure: " + message, PatternRunner.Matches("ab", pattern));
    }

    [TestMethod]
    [DataRow("\\Ka", "snip does not support \\K")]
    [DataRow("a\\yb", "snip does not support \\y")]
    [DataRow("a\\Y", "snip does not support \\Y")]
    [DataRow("\\p{Greek}", "invalid character property name {Greek}")]
    [DataRow("[[:^alpha:]b]", "snip cannot combine a negated POSIX bracket with other class members")]
    [DataRow("[\\p{^Alpha}]", "snip cannot negate \\p{^Alpha} inside a character class")]
    [DataRow("\\k<-1>", "invalid group name <-1>")]
    [DataRow("(?(x)a)", "invalid group name <x>")]
    [DataRow("(?(<1>)a)", "invalid group name <<1>>")]
    [DataRow("(?(1", "end pattern in group")]
    [DataRow("(?()a)", "invalid group name <>")]
    [DataRow("\\k<>", "invalid group name <>")]
    [DataRow("\\cé", "invalid pattern (UnrecognizedControlCharacter)")]
    public void Of_PatternSnipCannotTranslate_RefusesIt(string pattern, string message)
    {
        Assert.AreEqual("E:Regex failure: " + message, PatternRunner.Matches("ab", pattern));
    }
}
