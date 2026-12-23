using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing;

[TestClass]
public sealed class ViewedLineReaderTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow("one", "one")]
    [DataRow("one\n\ntwo\n", "one||two")]
    [DataRow("one\r\ntwo\r\r\nthree\r", "one|two\r|three")]
    public void TryRead_Lines_AreGos(string text, string expected) => Assert.AreEqual(expected, string.Join('|', ReadAll(Encoding.UTF8.GetBytes(text))));

    [TestMethod]
    public void TryRead_InvalidUtf8_IsOneReplacementForEachByte() =>
        Assert.AreEqual("a\uFFFD\uFFFD\uFFFDé𝄞\uFFFD", ReadAll([(byte)'a', 0xFF, 0xE2, 0x82, .. Encoding.UTF8.GetBytes("é𝄞"), 0xC3]).Single());

    [TestMethod]
    public void TryRead_LongLines_AreCutAsGduCutsThem()
    {
        Assert.AreEqual("4095|1", Lengths(new string('x', 4095) + "\ny"));
        Assert.AreEqual("4096|0|1", Lengths(new string('x', 4096) + "\ny"));
        Assert.AreEqual("4096|4096|808|1", Lengths(new string('x', 9000) + "\ny"));
        Assert.AreEqual("4096", Lengths(new string('x', 4095) + "\r"));
        Assert.AreEqual("4096|1", Lengths("z" + new string('x', 4096)));
    }

    [TestMethod]
    public void TryRead_SmallReads_GiveTheSameLines()
    {
        byte[] text = Encoding.UTF8.GetBytes($"one\n{new string('x', 5000)}\nthree");

        CollectionAssert.AreEqual(ReadAll(text), ReadAll(new OneByteStream(text)));
    }

    [TestMethod]
    public void TryRead_AFailure_ComesAfterWhatWasRead()
    {
        using InterruptibleStream stream = new(new FakeViewedFiles.ClosingStream("one\ntw"u8.ToArray()) { Failure = new IOException("bad") }, () => false, failure => failure.Message);
        ViewedLineReader reader = new(stream);

        Assert.IsTrue(reader.TryRead(out string? first));
        Assert.IsTrue(reader.TryRead(out string? second));
        Assert.IsFalse(reader.TryRead(out _));
        Assert.IsFalse(reader.TryRead(out _));

        Assert.AreEqual("one|tw", $"{first}|{second}");
        Assert.AreEqual("bad", reader.Failure?.Message);
    }

    private static string Lengths(string text) => string.Join('|', ReadAll(Encoding.UTF8.GetBytes(text)).Select(line => line.Length));

    private static List<string> ReadAll(byte[] text) => ReadAll(new MemoryStream(text));

    private static List<string> ReadAll(Stream text)
    {
        ViewedLineReader reader = new(text);
        List<string> lines = [];
        while (reader.TryRead(out string? line))
        {
            lines.Add(line);
        }

        Assert.IsNull(reader.Failure);
        return lines;
    }

    private sealed class OneByteStream(byte[] content) : MemoryStream(content)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 1));
    }
}
