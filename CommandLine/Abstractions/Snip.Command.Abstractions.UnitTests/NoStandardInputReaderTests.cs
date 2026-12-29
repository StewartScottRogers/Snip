namespace Snip.Command.Abstractions;

[TestClass]
public sealed class NoStandardInputReaderTests
{
    [TestMethod]
    public void ReadToEnd_GivesNothing()
    {
        using NoStandardInputReader reader = new();

        Assert.AreEqual(string.Empty, reader.ReadToEnd());
    }
}
