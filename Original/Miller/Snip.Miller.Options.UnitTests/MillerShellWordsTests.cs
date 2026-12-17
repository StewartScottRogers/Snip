namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerShellWordsTests
{
    [TestMethod]
    [DataRow("a  b\tc\nd", "a|b|c|d")]
    [DataRow("'x y' \"p q\" ''", "x y|p q|")]
    [DataRow("a\\ b c\\\nd", "a b|cd")]
    [DataRow("\"\\$\\`\\\"\\\\\\n\\\nz\"", "$`\"\\\\nz")]
    [DataRow("pre'mid'\"post\"", "premidpost")]
    [DataRow("", "")]
    public void Split_ShellText_GivesWords(string text, string expected)
    {
        (List<string> words, string? error) = MillerShellWords.Split(text);

        Assert.IsNull(error);
        Assert.AreEqual(expected, string.Join('|', words));
    }

    [TestMethod]
    [DataRow("'open", "Unterminated single-quoted string")]
    [DataRow("\"open", "Unterminated double-quoted string")]
    [DataRow("\"open\\", "Unterminated double-quoted string")]
    [DataRow("end\\", "Unterminated backslash-escape")]
    public void Split_Unterminated_GivesShellquoteError(string text, string expected)
    {
        (_, string? error) = MillerShellWords.Split(text);

        Assert.AreEqual(expected, error);
    }
}
