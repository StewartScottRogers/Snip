namespace Snip.StandardStreams;

[TestClass]
public sealed class FirstEscapeWriterTests
{
    private readonly StringWriter console = new() { NewLine = "\n" };
    private readonly List<string> writtenBefore = [];

    [TestMethod]
    [DataRow("plain", 0)]
    [DataRow("", 0)]
    [DataRow(null, 0)]
    [DataRow("a\u001b[31mred", 1)]
    [DataRow("\u001b[2K", 1, DisplayName = "no colour")]
    [DataRow("\u001b", 1, DisplayName = "the rest may follow")]
    [DataRow("\u001b]8;;file://x\u001b\\x\u001b]8;;\u001b\\", 0, DisplayName = "hyperlink")]
    public void Write_Text_CallsBackOnlyForAControlSequence(string? text, int expected)
    {
        using FirstEscapeWriter writer = Create();
        writer.Write(text);

        Assert.HasCount(expected, writtenBefore);
        Assert.AreEqual(text ?? string.Empty, console.ToString());
    }

    [TestMethod]
    public void Write_EveryForm_CallsBackBeforeTheEscapeIsWritten()
    {
        AssertCallsBackAfter("ab", writer => writer.Write("\u001b[0m"));
        AssertCallsBackAfter("ab", writer => writer.WriteLine("\u001b[0m"));
        AssertCallsBackAfter("ab", writer => writer.Write('\u001b'));
        AssertCallsBackAfter("ab", writer => writer.Write("x\u001b[0m".ToCharArray(), 1, 4));
        AssertCallsBackAfter("ab", writer => writer.Write("\u001b[0m".AsSpan()));
    }

    [TestMethod]
    public void Write_CharactersOutsideTheRangeGiven_DoNotCount()
    {
        using FirstEscapeWriter writer = Create();
        writer.Write("\u001b[0mab".ToCharArray(), 4, 2);

        Assert.IsEmpty(writtenBefore);
        Assert.AreEqual("ab", console.ToString());
    }

    [TestMethod]
    public void Write_ManyEscapes_CallsBackOnce()
    {
        using FirstEscapeWriter writer = Create();
        writer.WriteLine("\u001b[1ma\u001b[0m");
        writer.WriteLine("\u001b[1mb\u001b[0m");
        writer.WriteLine("c");

        Assert.HasCount(1, writtenBefore);
        Assert.AreEqual("\u001b[1ma\u001b[0m\n\u001b[1mb\u001b[0m\nc\n", console.ToString());
    }

    [TestMethod]
    public void EncodingAndFlush_AreTheConsoles()
    {
        using MemoryStream stream = new();
        using StreamWriter inner = new(stream);
        using FirstEscapeWriter writer = new(inner, () => { });
        writer.Write("a");
        writer.Flush();

        Assert.AreSame(inner.Encoding, writer.Encoding);
        Assert.AreEqual(1L, stream.Length);
    }

    private void AssertCallsBackAfter(string before, Action<TextWriter> write)
    {
        console.GetStringBuilder().Clear();
        writtenBefore.Clear();
        using FirstEscapeWriter writer = Create();
        writer.Write(before);
        write(writer);

        CollectionAssert.AreEqual(new[] { before }, writtenBefore);
    }

    private FirstEscapeWriter Create() => new(console, () => writtenBefore.Add(console.ToString()));
}
