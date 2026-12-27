using System.Text;
using Snip.Jq.Json.Reading;

namespace Snip.Jq.Json;

[TestClass]
public sealed class JqInputPiecesTests
{
    [TestMethod]
    public void Cut_LinesAcrossBlocks_EndAtEachLineFeed()
    {
        CollectionAssert.AreEqual(new[] { "a\n", "\n", "bc\n", "d" }, Text(JqInputPieces.Cut(Blocks("a\n\nb", "c\nd"))));
    }

    [TestMethod]
    public void Cut_LineLongerThanJqReadsAtOnce_IsGivenInParts()
    {
        string[] pieces = Text(JqInputPieces.Cut(Blocks(new string('a', 4000), new string('a', 4183) + "\nb")));

        CollectionAssert.AreEqual(new[] { 4091, 4091, 2, 1 }, pieces.Select(piece => piece.Length).ToArray());
        Assert.AreEqual("a\n", pieces[2]);
    }

    /// <summary>A character the 4091st byte cuts is completed, as measured of jq: its line is then counted later.</summary>
    [TestMethod]
    [DataRow(4090, "\u00e9", 4092)]
    [DataRow(4089, "\u00e9", 4091)]
    [DataRow(4089, "\u20ac", 4092)]
    [DataRow(4090, "\u20ac", 4093)]
    [DataRow(4090, "\ud83d\ude00", 4094)]
    public void Cut_CharacterAcrossTheLongestPiece_IsCompleted(int before, string character, int first)
    {
        byte[] line = Encoding.UTF8.GetBytes(new string('a', before) + character + "bc\n");

        // Cut within the character too: the block it starts in does not hold all of it.
        ReadOnlyMemory<byte>[] pieces = [.. JqInputPieces.Cut([line.AsMemory(0, before + 1), line.AsMemory(before + 1)])];

        Assert.AreEqual(first, pieces[0].Length);
        CollectionAssert.AreEqual(line, pieces.SelectMany(piece => piece.ToArray()).ToArray());
    }

    /// <summary>Bytes that are not UTF-8 complete nothing that does not continue them, so no LF goes uncounted.</summary>
    [TestMethod]
    public void Cut_UnfinishedCharacterBeforeALineFeed_EndsThePieceThere()
    {
        byte[] line = [.. Enumerable.Repeat((byte)'a', 4090), 0xF0, (byte)'\n'];

        Assert.AreEqual("4091,1", string.Join(',', JqInputPieces.Cut([line]).Select(piece => piece.Length)));
    }

    [TestMethod]
    public void Cut_ContinuationBytesAlone_CompleteNothing()
    {
        byte[] line = [.. Enumerable.Repeat((byte)0x80, 4095)];

        Assert.AreEqual("4091,4", string.Join(',', JqInputPieces.Cut([line]).Select(piece => piece.Length)));
    }

    [TestMethod]
    public void Cut_Nothing_GivesNoPiece()
    {
        Assert.IsEmpty(Text(JqInputPieces.Cut(Blocks(string.Empty))));
    }

    [TestMethod]
    [DataRow("a\r|\nb", "a\nb")]
    [DataRow("a\r|b\r|\r|\n", "a\rb\r\n")]
    [DataRow("a\r|", "a\r")]
    [DataRow("a\r|\u001a\n", "a\r")]
    [DataRow("a\r\n\u001ab|c", "a\n")]
    public void TranslateBlocks_AnyCut_ReadsAsTheWholeDoes(string blocks, string expected)
    {
        string[] translated = Text(JqTextModeInput.TranslateBlocks(Blocks(blocks.Split('|'))));

        Assert.AreEqual(expected, string.Concat(translated));
        Assert.IsFalse(translated.Contains(string.Empty));
    }

    private static IEnumerable<ReadOnlyMemory<byte>> Blocks(params string[] blocks) =>
        blocks.Select(block => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(block));

    private static string[] Text(IEnumerable<ReadOnlyMemory<byte>> blocks) => [.. blocks.Select(block => Encoding.UTF8.GetString(block.Span))];
}
