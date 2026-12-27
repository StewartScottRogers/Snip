namespace Snip.Console;

[TestClass]
public sealed class WindowsConsoleWriterTests
{
    private readonly List<string> written = [];

    private WindowsConsoleWriter Writer() => new(text => written.Add(text.ToString()));

    [TestMethod]
    public void Write_EveryOverload_ReachesTheConsoleAtOnceAsItIs()
    {
        using WindowsConsoleWriter writer = Writer();

        writer.Write('\u65E5');
        writer.Write("\u672C\u8A9E\u009B");
        writer.Write(['a', 'b', 'c'], 1, 1);
        writer.Write("\uD83D\uDE42".AsSpan());
        writer.Write((string?)null);
        writer.Write(string.Empty);

        CollectionAssert.AreEqual(new[] { "\u65E5", "\u672C\u8A9E\u009B", "b", "\uD83D\uDE42" }, written);
        Assert.AreEqual(System.Text.Encoding.Unicode, writer.Encoding);
    }

    [TestMethod]
    public void WriteLine_EndsTheLineAsTheWriterDoes()
    {
        using WindowsConsoleWriter writer = Writer();

        writer.WriteLine("a");

        Assert.AreEqual("a" + Environment.NewLine, string.Concat(written));
    }

    [TestMethod]
    public void Write_SurrogatePairInTwoWrites_IsWrittenWhole()
    {
        using WindowsConsoleWriter writer = Writer();

        writer.Write("a\uD83D");
        writer.Write('\uDE42');
        writer.Write('\uD83D');
        writer.Write("\uDE42b");

        CollectionAssert.AreEqual(new[] { "a", "\uD83D\uDE42", "\uD83D\uDE42b" }, written);
    }

    [TestMethod]
    public void Flush_WritesAHighSurrogateThatWaits_Once()
    {
        using WindowsConsoleWriter writer = Writer();
        writer.Write('\uD83D');

        writer.Flush();
        writer.Flush();

        CollectionAssert.AreEqual(new[] { "\uD83D" }, written);
    }

    [TestMethod]
    public void Write_LongText_IsGivenInPiecesThatSplitNoPair()
    {
        using WindowsConsoleWriter writer = Writer();
        string start = new('a', WindowsConsoleWriter.MostUnitsAtOnce - 1);

        writer.Write(start + "\uD83D\uDE42" + start);

        CollectionAssert.AreEqual(new[] { start, "\uD83D\uDE42" + start[1..], "a" }, written);
    }
}
