using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvjoin.UnitTests;

/// <summary>
/// The file object agate's <c>from_csv</c> reads (<c>agate/table/from_csv.py</c> lines 56-85): skipping, the
/// sniffing sample and the closed stream.
/// </summary>
[TestClass]
public sealed class CsvjoinInputTests
{
    [TestMethod]
    public void Sample_File_TakesTheNextCharactersWithoutMoving()
    {
        CsvjoinInput input = CsvjoinInput.File("f.csv", "utf-8", _ => new MemoryStream(Encoding.UTF8.GetBytes("skip\nab\ncd\n")));
        input.SkipLines(1);

        string sample = input.Sample(4);

        Assert.AreEqual("ab\nc", sample);
        Assert.AreEqual("ab\ncd\n", string.Concat(input.RemainingLines()));
    }

    [TestMethod]
    public void Sample_StandardInputWithoutSkipping_PeeksFromTheStart()
    {
        CsvjoinInput input = CsvjoinInput.StandardInput(new StringReader("a,b\n1,2\n"));

        Assert.AreEqual("a,b\n1", input.Sample(5));
    }

    [TestMethod]
    public void Sample_StandardInputSkippedPastAChunk_PeeksAfterTheChunksTextIOWrapperRead()
    {
        string first = new string('x', CsvjoinInput.TextChunkBytes + 9) + "\n";
        CsvjoinInput input = CsvjoinInput.StandardInput(new StringReader(first + "a,b\n" + new string('y', CsvjoinInput.TextChunkBytes) + "z"));
        input.SkipLines(1);

        string sample = input.Sample(3);

        Assert.AreEqual("yyy", sample);
    }

    [TestMethod]
    public void Sample_StandardInputSkippedAtTheEnd_IsEmpty()
    {
        CsvjoinInput input = CsvjoinInput.StandardInput(new StringReader("a\n"));
        input.SkipLines(3);

        Assert.AreEqual(string.Empty, input.Sample(10));
    }

    [TestMethod]
    public void SkipLines_ZeroOrLess_SkipsNothingAndKeepsThePeekAtTheStart()
    {
        CsvjoinInput input = CsvjoinInput.StandardInput(new StringReader("a\nb\n"));
        input.SkipLines(-2);

        Assert.AreEqual("a\nb\n", input.Sample(10));
        Assert.AreEqual("a\nb\n", input.ReadAll());
        Assert.AreEqual(string.Empty, input.ReadAll());
    }

    [TestMethod]
    public void FirstCodePoints_SurrogatePair_CountsAsOneCharacter()
    {
        Assert.AreEqual("\U0001F600a", CsvjoinInput.FirstCodePoints("\U0001F600ab", 2));
        Assert.AreEqual("ab", CsvjoinInput.FirstCodePoints("ab", 5));
    }

    [TestMethod]
    public void Close_File_MakesReadsFail()
    {
        CsvjoinInput input = CsvjoinInput.File("f.csv", "utf-8", _ => new MemoryStream([]));
        input.Close();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => input.RemainingLines());

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(CsvjoinInput.ClosedFileMessage, error.Message);
        Assert.IsTrue(input.IsClosed);
        Assert.IsFalse(input.IsStandardInput);
    }
}
