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
    [DataRow("./d\u001bx", true, "./d\\u{1b}x")]
    [DataRow("./e e\u0007", true, "'./e e\\u{7}'")]
    [DataRow("./e e\u0007", false, "./e e\\u{7}")]
    [DataRow("it's\u001bx", true, "\"it's\\u{1b}x\"")]
    [DataRow("t\tb", true, "t\\tb")]
    [DataRow("n\nl\r\u007f", false, "n\\nl\\r\\u{7f}")]
    [DataRow("in\u009bn", true, "in\u009bn")]
    public void Apply_ControlCharacters_AreEscapedAndNeverQuoteAName(string name, bool quote, string expected)
    {
        string shown = NameQuoting.Apply(name, quote);

        Assert.AreEqual(expected, shown);
    }

    [TestMethod]
    public void Apply_NullName_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => NameQuoting.Apply(null!, quote: true));
    }
}
