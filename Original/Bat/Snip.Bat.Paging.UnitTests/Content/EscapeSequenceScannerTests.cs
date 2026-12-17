using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins EscapeSequenceScanner to bat 0.27.0's EscapeSequenceOffsetsIterator.</summary>
[TestClass]
public sealed class EscapeSequenceScannerTests
{
    [TestMethod]
    [DataRow("plain\ttext", false)]
    [DataRow("a\u001B[31m", true)]
    [DataRow("a\u009B31m", true)]
    [DataRow("a\u0085b", false)]
    public void HasIntroducer_Text_FindsEscapeOrC1Introducer(string text, bool expected)
    {
        Assert.AreEqual(expected, EscapeSequenceScanner.HasIntroducer(text));
    }

    [TestMethod]
    public void Scan_TextAndCsi_ReturnsTheirStretches()
    {
        IReadOnlyList<EscapeSequenceSegment> segments = EscapeSequenceScanner.Scan("ab\u001B[1;31mc");

        CollectionAssert.AreEqual(
            new[] { new EscapeSequenceSegment(0, 2, true), new EscapeSequenceSegment(2, 9, false), new EscapeSequenceSegment(9, 10, true) },
            segments.ToArray());
    }

    [TestMethod]
    public void Scan_NfOpenAtEnd_EndsTheStretchBeforeTheOpenCharacter()
    {
        IReadOnlyList<EscapeSequenceSegment> segments = EscapeSequenceScanner.Scan("a\u001B(");

        CollectionAssert.AreEqual(
            new[] { new EscapeSequenceSegment(0, 1, true), new EscapeSequenceSegment(1, 2, false) },
            segments.ToArray());
    }

    [TestMethod]
    public void Scan_EmptyText_ReturnsNoStretches()
    {
        Assert.IsEmpty(EscapeSequenceScanner.Scan(string.Empty));
    }
}
