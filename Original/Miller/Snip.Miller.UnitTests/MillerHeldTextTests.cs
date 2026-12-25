using System.Text;
using Snip.Cancellation;
using Snip.Miller.Records;

namespace Snip.Miller;

[TestClass]
public sealed class MillerHeldTextTests
{
    /// <summary>mlr loses a batch of any size (measured with 20 MB), so this is as much as is held, and not less, while an error may still come.</summary>
    [TestMethod]
    public void Write_LimitIsReached_WritesAllThatIsHeld()
    {
        using PiecesWriter destination = new();
        using MillerHeldText held = new(destination, CancellationToken.None);

        held.Write(new string('x', (16 * 1024 * 1024) - 1));
        int writesBelowTheLimit = destination.Pieces.Count;
        held.Write('y');

        Assert.AreEqual(0, writesBelowTheLimit);
        Assert.AreEqual(0, held.Length);
        Assert.AreEqual(16 * 1024 * 1024, destination.Pieces.Sum(piece => piece.Length));
        Assert.AreEqual(16 * 1024, destination.Pieces.Max(piece => piece.Length));
        Assert.EndsWith("xy", destination.Pieces[^1]);
    }

    [TestMethod]
    public void StopHolding_LaterText_IsWrittenPieceByPiece()
    {
        using PiecesWriter destination = new();
        using MillerHeldText held = new(destination, CancellationToken.None);

        held.Write("held");
        held.StopHolding();
        string afterStopping = destination.Text;
        held.Write(new string('a', MillerHeldText.PieceLength + 1));

        Assert.AreEqual("held", afterStopping);
        Assert.AreEqual("held".Length + MillerHeldText.PieceLength, destination.Text.Length);
        Assert.AreEqual(1, held.Length);
    }

    [TestMethod]
    public void Write_EveryOverload_KeepsTheOrder()
    {
        using PiecesWriter destination = new();
        using MillerHeldText held = new(destination, CancellationToken.None);

        held.Write('a');
        held.Write("bc");
        held.Write((string?)null);
        held.Write(['x', 'd', 'e', 'x'], 1, 2);
        held.Write("fg".AsSpan());
        held.Write(new StringBuilder("h"));
        held.WriteOut();
        held.WriteOut();

        Assert.AreEqual("abcdefgh", string.Join('|', destination.Pieces));
        Assert.AreEqual(destination.Encoding, held.Encoding);
    }

    [TestMethod]
    public void Drop_FinishedAndUnfinishedPieces_AreNeverWritten()
    {
        using PiecesWriter destination = new();
        using MillerHeldText held = new(destination, CancellationToken.None);

        held.Write(new string('x', (2 * MillerHeldText.PieceLength) + 5));
        int lengthBefore = held.Length;
        held.Drop();
        held.Write("kept");
        held.WriteOut();

        Assert.AreEqual((2 * MillerHeldText.PieceLength) + 5, lengthBefore);
        Assert.AreEqual("kept", destination.Text);
    }

    [TestMethod]
    public void Write_RunIsCancelled_Throws()
    {
        using MillerHeldText held = new(TextWriter.Null, new CancellationToken(true));

        Assert.ThrowsExactly<OperationCanceledException>(() => held.Write("x"));
    }

    /// <summary>What is cut between two pieces comes out as the same bytes, wherever the cut falls, and no writer is given half a character.</summary>
    [TestMethod]
    [DataRow("\u007f", DisplayName = "one byte")]
    [DataRow("\u00ff", DisplayName = "last character kept in one byte")]
    [DataRow("\u0100", DisplayName = "first character that is not")]
    [DataRow("\u20ac", DisplayName = "three bytes")]
    [DataRow("\U0001f600", DisplayName = "surrogate pair")]
    [DataRow("\udc80", DisplayName = "byte that is not UTF-8")]
    [DataRow("\udcff\udcfe", DisplayName = "two such bytes")]
    [DataRow("\udcff\U0001f600\udc80", DisplayName = "surrogate pair between two such bytes")]
    [DataRow("\ud83d", DisplayName = "first half alone")]
    [DataRow("\ud83d\U0001f600", DisplayName = "first half alone before a pair")]
    public void WriteOut_CharacterAtTheEndOfAPiece_KeepsEveryByte(string character)
    {
        for (int before = MillerHeldText.PieceLength - 5; before <= MillerHeldText.PieceLength + 1; before++)
        {
            foreach (bool stopsHolding in new[] { false, true })
            {
                string text = new string('a', before) + character + new string('b', MillerHeldText.PieceLength) + character;

                (byte[] bytes, string given, IReadOnlyList<string> pieces) = WriteThrough(text, stopsHolding);

                Assert.IsTrue(MillerTextEncoding.Instance.GetBytes(text).AsSpan().SequenceEqual(bytes), $"bytes, {before} before");
                Assert.AreEqual(MillerTextEncoding.WithoutLoneBytes(text), given, $"text, {before} before");
                Assert.AreEqual(text, string.Concat(pieces), $"pieces, {before} before");
                Assert.IsFalse(
                    pieces.Zip(pieces.Skip(1)).Any(pair => char.IsHighSurrogate(pair.First[^1]) && char.IsLowSurrogate(pair.Second[0])),
                    $"a pair was cut, {before} before");
            }
        }
    }

    /// <summary>Writes a text through the held text to a stream, as <c>snip</c> does, to a caller's writer, as the .NET API and the MCP server do, and to one that keeps the pieces.</summary>
    private static (byte[] Bytes, string Given, IReadOnlyList<string> Pieces) WriteThrough(string text, bool stopsHolding)
    {
        using MemoryStream stream = new();
        using StreamWriter console = new(stream, new UTF8Encoding(false));
        using StringWriter caller = new();
        using CancellableCalls calls = new(CancellationToken.None);
        using PiecesWriter pieces = new();
        foreach (TextWriter destination in new[] { MillerByteStreams.Output(console, calls), MillerByteStreams.Output(caller, calls), pieces })
        {
            using MillerHeldText held = new(destination, CancellationToken.None);
            if (stopsHolding)
            {
                held.StopHolding();
            }

            held.Write(text);
            held.WriteOut();
        }

        return (stream.ToArray(), caller.ToString(), pieces.Pieces);
    }

    private sealed class PiecesWriter : TextWriter
    {
        public List<string> Pieces { get; } = [];

        public string Text => string.Concat(this.Pieces);

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(string? value) => this.Pieces.Add(value!);
    }
}
