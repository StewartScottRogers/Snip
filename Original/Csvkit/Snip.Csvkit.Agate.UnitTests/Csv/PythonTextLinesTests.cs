using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins splitting text as a Python text file opened with <c>newline=''</c> yields lines.</summary>
[TestClass]
public sealed class PythonTextLinesTests
{
    [TestMethod]
    public void SplitKeepingLineEnds_MixedLineEnds_KeepsEachEnding()
    {
        CollectionAssert.AreEqual(
            new[] { "a\n", "b\r\n", "c\r", "d" },
            PythonTextLines.SplitKeepingLineEnds("a\nb\r\nc\rd").ToArray());
    }

    [TestMethod]
    public void SplitKeepingLineEnds_EmptyOrEndingInCarriageReturn_SplitsAsPython()
    {
        Assert.IsEmpty(PythonTextLines.SplitKeepingLineEnds(string.Empty));
        CollectionAssert.AreEqual(new[] { "a\r" }, PythonTextLines.SplitKeepingLineEnds("a\r").ToArray());
    }
}
