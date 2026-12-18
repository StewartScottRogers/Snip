using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Stats.Values;

[TestClass]
public sealed class GoRegexErrorTextTests
{
    [TestMethod]
    public void Of_MissingClosingParenthesis_IsGoText()
    {
        RegexParseException exception = Assert.ThrowsExactly<RegexParseException>(() => new Regex("("));

        string text = GoRegexErrorText.Of("(", exception);

        Assert.AreEqual("missing closing ): `(`", text);
    }

    [TestMethod]
    public void Of_ErrorGoWordsDifferently_KeepsDotNetText()
    {
        RegexParseException exception = Assert.ThrowsExactly<RegexParseException>(() => new Regex(@"\pX"));

        string text = GoRegexErrorText.Of(@"\pX", exception);

        Assert.AreEqual(exception.Message, text);
    }
}
