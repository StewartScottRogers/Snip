using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins ContentLines to the lines bat 0.27.0's InputReader reads, and to what it waits for: measured on 2026-12-24 with input that came in pieces.</summary>
[TestClass]
public sealed class ContentLinesTests
{
    [TestMethod]
    public void Read_EmptyInput_GivesNoLinesAndReadsOnce()
    {
        PieceSource source = new();

        ContentLines lines = ContentLines.Open(source.ToContent(), givesPieces: false);

        Assert.IsNull(lines.ContentType);
        Assert.IsEmpty(lines.FirstLine);
        Assert.IsEmpty(lines.Read());
        Assert.AreEqual(1, source.Reads);
    }

    [TestMethod]
    [DataRow("a\nb\tc", ContentType.Utf8, new[] { "a\n", "b\tc" })]
    [DataRow("x\u0000y\nz\n", ContentType.Binary, new[] { "x\u0000y\n", "z\n" })]
    [DataRow("\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000c\u0000\n\u0000", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000", "c\u0000\n\u0000" })]
    [DataRow("\u00FF\u00FE\n\u0000a", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FE\n\u0000", "a" })]
    [DataRow("\u00FF\u00FEa\u0000", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FEa\u0000" })]
    [DataRow("\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n\u0000c\u0000\n", ContentType.Utf16BigEndian, new[] { "\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n", "\u0000c\u0000\n" })]
    [DataRow("\u00FE\u00FFN\n\u0000\n\u0000c", ContentType.Utf16BigEndian, new[] { "\u00FE\u00FFN\n\u0000\n", "\u0000c" })]
    public void Read_Content_GivesBatsLinesWholeOrOneByteAtATime(string content, ContentType contentType, string[] expected)
    {
        ContentLines whole = ContentLines.Open(BufferedContent.Of(Latin1.Bytes(content)), givesPieces: false);
        ContentLines split = ContentLines.Open(new PieceSource([.. content.Select(character => character.ToString())]).ToContent(), givesPieces: false);

        Assert.AreEqual(contentType, whole.ContentType);
        Assert.AreEqual(contentType, split.ContentType);
        AssertLines(expected, whole.Read());
        AssertLines(expected, split.Read());
    }

    [TestMethod]
    public void Open_LaterLinesHaveNotArrived_AsksOnlyForTheFirst()
    {
        PieceSource source = new("on", "e\n", "tw\u0000o\n");

        ContentLines lines = ContentLines.Open(source.ToContent(), givesPieces: false);

        Assert.AreEqual(2, source.Reads);
        Assert.AreEqual(ContentType.Utf8, lines.ContentType);
    }

    [TestMethod]
    public void Open_NulInALaterLineOfTheFirstRead_IsBinary() =>
        Assert.AreEqual(ContentType.Binary, ContentLines.Open(new PieceSource("one\ntw\u0000o\n").ToContent(), givesPieces: false).ContentType);

    [TestMethod]
    [DataRow(false, new[] { "a\n", "bc\n", "d" })]
    [DataRow(true, new[] { "a\n", "b", "c\n", "d" })]
    public void Read_LineInPieces_IsGivenAsItArrivesOnlyWhenAsked(bool givesPieces, string[] expected) =>
        AssertLines(expected, ContentLines.Open(new PieceSource("a", "\nb", "c\nd").ToContent(), givesPieces).Read());

    [TestMethod]
    public void Open_SecondInputOfTheSameSource_GoesOnWhereTheFirstStopped()
    {
        BufferedContent content = new PieceSource("a\nb\nc\n").ToContent();

        AssertLines(["a\n", "b\n"], ContentLines.Open(content, givesPieces: false).Read().Take(2));
        AssertLines(["c\n"], ContentLines.Open(content, givesPieces: false).Read());
    }

    [TestMethod]
    public void Read_LineLongerThanAllowed_Throws()
    {
        PieceSource source = new("abc", "de", "f\n");

        AssertLines(["abcdef\n"], ContentLines.Open(new BufferedContent(source.Read, 7), givesPieces: false).Read());
        Assert.ThrowsExactly<InvalidDataException>(() => ContentLines.Open(new BufferedContent(new PieceSource("abc", "de", "f\n").Read, 6), givesPieces: false));
    }

    [TestMethod]
    public void Open_NoContent_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => ContentLines.Open(null!, givesPieces: false));

    private static void AssertLines(IEnumerable<string> expected, IEnumerable<byte[]> lines) =>
        CollectionAssert.AreEqual(expected.Select(Latin1.Bytes).Select(Convert.ToHexString).ToArray(), lines.Select(Convert.ToHexString).ToArray());

    /// <summary>Hands over one piece of input for each read.</summary>
    private sealed class PieceSource(params string[] pieces)
    {
        public int Reads { get; private set; }

        public BufferedContent ToContent() => new(Read);

        public int Read(byte[] buffer)
        {
            byte[] piece = Reads < pieces.Length ? Latin1.Bytes(pieces[Reads]) : [];
            Reads++;
            piece.CopyTo(buffer, 0);
            return piece.Length;
        }
    }
}
