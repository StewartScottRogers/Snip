using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>
/// The file object agate's <c>from_csv</c> reads (<c>agate/table/from_csv.py</c> lines 56-85): skipping, the
/// sniffing sample and the closed stream.
/// </summary>
[TestClass]
public sealed class AgateCsvInputTests
{
    [TestMethod]
    public void Sample_File_TakesTheNextCharactersWithoutMoving()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["skip\n", "ab\n", "cd\n"], isStandardInput: false);
        input.SkipLines(1);

        string sample = input.Sample(4);

        Assert.AreEqual("ab\nc", sample);
        Assert.AreEqual("ab\ncd\n", string.Concat(input.RemainingLines()));
    }

    [TestMethod]
    public void Sample_StandardInputWithoutSkipping_PeeksFromTheStart()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["a,b\n", "1,2\n"], isStandardInput: true);

        Assert.AreEqual("a,b\n1", input.Sample(5));
    }

    [TestMethod]
    public void Sample_StandardInputSkippedPastAChunk_PeeksAfterTheChunksTextIOWrapperRead()
    {
        string first = new string('x', AgateCsvInput.TextChunkBytes + 9) + "\n";
        AgateCsvInput input = AgateCsvInput.FromLines([first, "a,b\n", new string('y', AgateCsvInput.TextChunkBytes) + "z"], isStandardInput: true);
        input.SkipLines(1);

        string sample = input.Sample(3);

        Assert.AreEqual("yyy", sample);
    }

    [TestMethod]
    public void Sample_StandardInputSkippedAtTheEnd_IsEmpty()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["a\n"], isStandardInput: true);
        input.SkipLines(3);

        Assert.AreEqual(string.Empty, input.Sample(10));
    }

    [TestMethod]
    public void Sample_StandardInputMadeWithoutBytes_PeeksTheLines()
    {
        AgateCsvInput input = new(true, () => ["a,b\n"]);

        Assert.AreEqual("a,", input.Sample(2));
    }

    [TestMethod]
    public void Sample_StandardInputWithItsBytes_PeeksThemAsUtf8IgnoringErrors()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["\u00E9;b\n"], isStandardInput: true, bufferBytes: [0xE9, (byte)';', (byte)'b', (byte)'\n']);

        Assert.AreEqual(";b\n", input.Sample(10));
    }

    [TestMethod]
    public void Sample_PastACSsizeT_RaisesOverflowError()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["a\n"], isStandardInput: false);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => input.Sample(System.Numerics.BigInteger.Pow(10, 20)));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("Python int too large to convert to C ssize_t", error.Message);
    }

    [TestMethod]
    public void SkipLines_ZeroOrLess_SkipsNothingAndKeepsThePeekAtTheStart()
    {
        AgateCsvInput input = AgateCsvInput.FromLines(["a\n", "b\n"], isStandardInput: true);
        input.SkipLines(-2);

        Assert.AreEqual("a\nb\n", input.Sample(10));
        Assert.AreEqual("a\nb\n", string.Concat(input.RemainingLines()));
        Assert.AreEqual(string.Empty, string.Concat(input.RemainingLines()));
    }

    [TestMethod]
    public void Constructor_LinesAreReadOnlyWhenFirstNeeded()
    {
        int reads = 0;
        AgateCsvInput input = new(false, () =>
        {
            reads++;
            return ["a\n"];
        });
        input.SkipLines(0);

        Assert.AreEqual(0, reads);
        Assert.AreEqual("a\n", string.Concat(input.RemainingLines()));
        Assert.AreEqual(1, reads);
    }

    [TestMethod]
    public void FirstCodePoints_SurrogatePair_CountsAsOneCharacter()
    {
        Assert.AreEqual("\U0001F600a", AgateCsvInput.FirstCodePoints("\U0001F600ab", 2));
        Assert.AreEqual("ab", AgateCsvInput.FirstCodePoints("ab", 5));
    }

    [TestMethod]
    public void Close_File_MakesReadsFail()
    {
        AgateCsvInput input = AgateCsvInput.FromLines([], isStandardInput: false);
        input.Close();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => input.RemainingLines());

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(AgateCsvInput.ClosedFileMessage, error.Message);
        Assert.IsTrue(input.IsClosed);
        Assert.IsFalse(input.IsStandardInput);
        Assert.AreEqual(AgateCsvInput.ClosedFileMessage, Assert.ThrowsExactly<PythonException>(() => input.Sample(1)).Message);
        Assert.AreEqual(AgateCsvInput.ClosedFileMessage, Assert.ThrowsExactly<PythonException>(() => input.SkipLines(1)).Message);
    }

    [TestMethod]
    public void Close_StandardInput_MakesThePeekFail()
    {
        AgateCsvInput input = AgateCsvInput.FromLines([], isStandardInput: true);
        input.Close();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => input.Sample(1));

        Assert.AreEqual(AgateCsvInput.PeekOfClosedFileMessage, error.Message);
    }
}
