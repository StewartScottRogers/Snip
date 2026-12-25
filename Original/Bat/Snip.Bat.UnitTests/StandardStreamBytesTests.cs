using System.Text;

namespace Snip.Bat;

[TestClass]
public sealed class StandardStreamBytesTests
{
    [TestMethod]
    public void Write_BetweenTextsTheWriterHoldsBack_KeepsTheOrder()
    {
        using MemoryStream stream = new();
        using StreamWriter output = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        output.Write("é");
        StandardStreamBytes.Write(output, [0xE9, 0x00]);
        output.Write("b");
        output.Flush();

        Assert.AreEqual("C3A9E90062", Convert.ToHexString(stream.ToArray()));
    }

    [TestMethod]
    public void ReadToEnd_ReaderWithoutAStream_GivesItsTextAsUtf8()
    {
        using StringReader input = new("é");

        Assert.AreEqual("C3A9", Convert.ToHexString(StandardStreamBytes.ReadToEnd(input)));
    }
}
