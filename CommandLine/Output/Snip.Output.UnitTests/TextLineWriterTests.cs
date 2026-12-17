namespace Snip.Output.UnitTests;

[TestClass]
public sealed class TextLineWriterTests
{
    [TestMethod]
    public void Write_DefaultTerminator_EndsEachLineWithLineFeedOnEveryPlatform()
    {
        using StringWriter output = new() { NewLine = "\r\n" };
        TextLineWriter writer = new(output);

        writer.Write("one");
        writer.Write("");
        writer.Write("caf\u00e9");

        Assert.AreEqual("one\n\ncaf\u00e9\n", output.ToString());
    }

    [TestMethod]
    public void Write_NulTerminator_EndsEachLineWithNul()
    {
        using StringWriter output = new();
        TextLineWriter writer = new(output, '\0');

        writer.Write("a\nb");
        writer.Write("c");

        Assert.AreEqual("a\nb\0c\0", output.ToString());
    }

    [TestMethod]
    public void Constructor_NullOutput_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new TextLineWriter(null!));
    }
}
