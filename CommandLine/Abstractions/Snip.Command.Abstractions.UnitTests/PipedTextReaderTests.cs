namespace Snip.Command.Abstractions;

[TestClass]
public sealed class PipedTextReaderTests
{
    [TestMethod]
    public void ReadToEnd_GivesTheText()
    {
        using PipedTextReader reader = new("a\nb\n");

        Assert.AreEqual("a\nb\n", reader.ReadToEnd());
    }
}
