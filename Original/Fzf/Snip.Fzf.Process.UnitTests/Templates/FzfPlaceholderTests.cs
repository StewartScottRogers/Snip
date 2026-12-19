namespace Snip.Fzf.Process.Templates;

/// <summary>fzf 0.76.0's <c>placeholder</c> pattern and <c>parsePlaceholder</c>, read from <c>src/terminal.go</c>.</summary>
[TestClass]
public sealed class FzfPlaceholderTests
{
    [TestMethod]
    [DataRow("{+sfr1..2}", "{1..2}", FzfPlaceholderFlags.Plus | FzfPlaceholderFlags.PreserveSpace | FzfPlaceholderFlags.File | FzfPlaceholderFlags.Raw)]
    [DataRow("{*n}", "{}", FzfPlaceholderFlags.Asterisk | FzfPlaceholderFlags.Number)]
    [DataRow("{q:s2}", "{q:2}", FzfPlaceholderFlags.ForceUpdate | FzfPlaceholderFlags.PreserveSpace)]
    [DataRow("{q}", "{q}", FzfPlaceholderFlags.ForceUpdate)]
    [DataRow("{fzf:prompt}", "{fzf:prompt}", FzfPlaceholderFlags.ForceUpdate)]
    [DataRow("{}", "{}", FzfPlaceholderFlags.None)]
    public void Parse_Placeholder_SeparatesFlagsFromBody(string match, string body, FzfPlaceholderFlags flags)
    {
        Assert.AreEqual(new FzfPlaceholder(false, body, flags), FzfPlaceholder.Parse(match));
    }

    [TestMethod]
    public void Parse_Escaped_DropsTheBackslashAndKeepsTheFlags()
    {
        Assert.AreEqual(new FzfPlaceholder(true, "{+1}", FzfPlaceholderFlags.None), FzfPlaceholder.Parse("\\{+1}"));
    }

    [TestMethod]
    [DataRow("{}")]
    [DataRow("{+f}")]
    [DataRow("{fn}")]
    [DataRow("{q:1..2}")]
    [DataRow("{fzf:action}")]
    [DataRow("\\{1}")]
    public void Pattern_Placeholder_Matches(string text)
    {
        Assert.AreEqual(text, FzfPlaceholder.Pattern.Match(text).Value);
    }

    [TestMethod]
    [DataRow("{x}")]
    [DataRow("{nn}")]
    [DataRow("{q:}")]
    [DataRow("{fzf:other}")]
    public void Pattern_NotAPlaceholder_DoesNotMatch(string text)
    {
        Assert.IsFalse(FzfPlaceholder.Pattern.IsMatch(text));
    }
}
