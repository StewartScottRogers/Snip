namespace Snip.Fzf.Process.Templates;

[TestClass]
public sealed class FzfPlaceholderDelimiterTests
{
    [TestMethod]
    public void Awk_HasNeitherLiteralNorPattern()
    {
        Assert.IsNull(FzfPlaceholderDelimiter.Awk.Literal);
        Assert.IsNull(FzfPlaceholderDelimiter.Awk.Pattern);
    }

    [TestMethod]
    public void Factories_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPlaceholderDelimiter.OfLiteral(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPlaceholderDelimiter.OfPattern(null!));
    }
}
