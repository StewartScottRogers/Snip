namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class SmartCaseTests
{
    // Each answer below was measured with the pinned rg 16.0.0 (rg -S on "Lu x", "lu y" and "AB 1").
    [TestMethod]
    [DataRow("\\p{Lu}", false)]
    [DataRow("\\p{Ll}u", true)]
    [DataRow("\\pLu", true)]
    [DataRow("\\PLfoo", true)]
    [DataRow("\\x41", false)]
    [DataRow("l\\u0055", false)]
    [DataRow("(?i)lu", true)]
    [DataRow("[[:upper:]]", false)]
    [DataRow("a{1}", true)]
    [DataRow("(?P<Name>lu)", true)]
    [DataRow("\\.|lu", true)]
    [DataRow("\\Sar", true)]
    [DataRow("Foo", false)]
    [DataRow("\u2160|lu", false)]
    [DataRow("\u2170|lu", true)]
    [DataRow("\u24B6|lu", false)]
    [DataRow("\\x{2160}|lu", false)]
    [DataRow("\u01C5|lu", true)]
    [DataRow("\uD801\uDC00|lu", false)]
    [DataRow("\uD801\uDC28|lu", true)]
    public void IgnoresCase_RegexPattern_FollowsRipgrepsSmartCaseRule(string pattern, bool expected)
    {
        bool ignores = SmartCase.IgnoresCase([pattern], fixedStrings: false);

        Assert.AreEqual(expected, ignores);
    }

    [TestMethod]
    [DataRow("\\", true)]
    [DataRow("\\w", false)]
    [DataRow("\\pL", false)]
    [DataRow("(?i", false)]
    [DataRow("(", false)]
    [DataRow("[", false)]
    [DataRow("\\p", false)]
    [DataRow("\\p{L", false)]
    [DataRow("\\.", true)]
    public void IgnoresCase_PatternEndingMidConstruct_StopsAtItsEnd(string pattern, bool expected)
    {
        bool ignores = SmartCase.IgnoresCase([pattern], fixedStrings: false);

        Assert.AreEqual(expected, ignores);
    }

    [TestMethod]
    [DataRow("lu", true)]
    [DataRow("LU", false)]
    [DataRow("", false)]
    public void IgnoresCase_FixedStrings_ReadsEveryCharacterAsALiteral(string pattern, bool expected)
    {
        bool ignores = SmartCase.IgnoresCase([pattern], fixedStrings: true);

        Assert.AreEqual(expected, ignores);
    }

    [TestMethod]
    public void IgnoresCase_OnePatternWithUppercase_KeepsCaseForAll()
    {
        bool ignores = SmartCase.IgnoresCase(["foo", "Bar"], fixedStrings: false);

        Assert.IsFalse(ignores);
    }
}
