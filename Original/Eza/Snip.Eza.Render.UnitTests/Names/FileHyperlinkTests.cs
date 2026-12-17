using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class FileHyperlinkTests
{
    [TestMethod]
    [DataRow(@"C:\Users\a b\x.txt", @"C:\Users\a%20b\x.txt")]
    [DataRow(@"\\?\C:\T\sub", @"C:\T\sub")]
    [DataRow("/home/u/é.txt", "/home/u/%C3%A9.txt")]
    [DataRow("/t/b#x%!$&()+,;=@[^`{~", "/t/b#x%!$&()+,;=@[^`{~")]
    [DataRow("/t/a\tb\u007f", "/t/a%09b%7F")]
    public void Open_Path_EncodesAsEza(string path, string expectedTarget)
    {
        string open = FileHyperlink.Open(path);

        Assert.AreEqual("\u001b]8;;file://" + expectedTarget + "\u001b\\", open);
    }

    [TestMethod]
    public void Close_IsTheEmptyOsc8Link()
    {
        Assert.AreEqual("\u001b]8;;\u001b\\", FileHyperlink.Close);
    }

    [TestMethod]
    public void Open_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FileHyperlink.Open(null!));
    }
}
