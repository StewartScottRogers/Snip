namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexSyntaxExceptionTests
{
    [TestMethod]
    public void Message_CodeAndExpression_IsGosErrorText()
    {
        GoRegexSyntaxException failure = new(GoRegexSyntaxException.MissingParenthesis, "(");

        Assert.AreEqual("error parsing regexp: missing closing ): `(`", failure.Message);
    }
}
