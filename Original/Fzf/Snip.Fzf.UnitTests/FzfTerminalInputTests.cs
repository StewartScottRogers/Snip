namespace Snip.Fzf;

[TestClass]
public sealed class FzfTerminalInputTests
{
    [TestMethod]
    public void IsOfThisProcess_OnlyTheConsolesReaderAndARedirectedStream()
    {
        using StringReader console = new("console");
        using StringReader text = new("text");
        using StreamReader redirected = new(new MemoryStream());

        Assert.IsTrue(FzfTerminalInput.IsOfThisProcess(console, console));
        Assert.IsTrue(FzfTerminalInput.IsOfThisProcess(redirected, console));
        Assert.IsFalse(FzfTerminalInput.IsOfThisProcess(text, console));
        Assert.IsFalse(FzfTerminalInput.IsOfThisProcess(TextReader.Null, console));
        Assert.IsFalse(FzfTerminalInput.IsOfThisProcess(StreamReader.Null, console));
    }

    [TestMethod]
    public void OpenBytes_GivesAStreamsBytesAsTheyAreAndATextAsUtf8()
    {
        using MemoryStream file = new([0xFF, (byte)'\n']);
        using StreamReader redirected = new(file);
        using StringReader text = new("é");
        using MemoryStream copied = new();

        FzfTerminalInput.OpenBytes(text).CopyTo(copied);

        Assert.AreSame(file, FzfTerminalInput.OpenBytes(redirected));
        CollectionAssert.AreEqual(new byte[] { 0xC3, 0xA9 }, copied.ToArray());
    }
}
