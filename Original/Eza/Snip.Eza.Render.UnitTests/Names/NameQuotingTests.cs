using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class NameQuotingTests
{
    [TestMethod]
    [DataRow("a.txt", "a.txt")]
    [DataRow("has space.txt", "'has space.txt'")]
    [DataRow("it's.txt", "\"it's.txt\"")]
    [DataRow("q'x y", "\"q'x y\"")]
    [DataRow("b!x", "b!x")]
    [DataRow("b$x&(+,;=@[^`{~#%", "b$x&(+,;=@[^`{~#%")]
    public void Apply_QuotingOn_QuotesAsEza(string name, string expected)
    {
        string quoted = NameQuoting.Apply(name, quote: true);

        Assert.AreEqual(expected, quoted);
    }

    [TestMethod]
    [DataRow("has space.txt")]
    [DataRow("it's.txt")]
    public void Apply_NoQuotes_ReturnsNameUnchanged(string name)
    {
        string quoted = NameQuoting.Apply(name, quote: false);

        Assert.AreEqual(name, quoted);
    }

    [TestMethod]
    public void Apply_NullName_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => NameQuoting.Apply(null!, quote: true));
    }
}
