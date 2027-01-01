namespace Snip.Diff.Comparison;

/// <summary>
/// Which repeated lines are left out of the search. A pattern is one file's lines: <c>u</c> is a line the other file lacks,
/// <c>C</c> one it has many times, <c>k</c> one it has once. The answer keeps <c>C</c> where the line is searched and writes
/// <c>x</c> where it is left out. Each was measured from the pinned diff (ADR-0591).
/// </summary>
[TestClass]
public sealed class LeftOutLinesTests
{
    [TestMethod]
    [DataRow("uuuuCuuuu", "uuuuxuuuu")]
    [DataRow("C", "C")]
    [DataRow("uuuCCC", "uuuCCC")]
    [DataRow("CuuuCuuu", "Cuuuxuuu")]
    [DataRow("uuuCuuCuuu", "uuuxuuxuuu")]
    [DataRow("uuuCuCuCuuu", "uuuCuCuCuuu")]
    [DataRow("uuuCCuuuu", "uuuCCuuuu")]
    [DataRow("uCuuuuCuuu", "uCuuuuxuuu")]
    [DataRow("uuCuuuu", "uuCuuuu")]
    [DataRow("uuuuuuuuuuuuuuuuuuuuCCuuuuuuuuuuuu", "uuuuuuuuuuuuuuuuuuuuxxuuuuuuuuuuuu")]
    [DataRow("uuuuuuuuuuuuuuuuuuuuCCCuuuuuuuuuuuu", "uuuuuuuuuuuuuuuuuuuuCCCuuuuuuuuuuuu")]
    [DataRow("uuuuuuuuuuuuuuuuuuuuCCCCCuuuuuuuuuuuu", "uuuuuuuuuuuuuuuuuuuuCCCCCuuuuuuuuuuuu")]
    public void Of_LeavesOutFrequentLinesWellInsideAStretch(string pattern, string expected) => Assert.AreEqual(expected, Settle(pattern, times: 20));

    [TestMethod]
    public void Of_SearchesFrequentLinesNearTheEndsOfAStretch()
    {
        string pattern = new string('u', 40) + "CuuCuuCuuCuu";

        Assert.AreEqual(new string('u', 40) + "xuuCuuCuuCuu", Settle(pattern, times: 20));
    }

    [TestMethod]
    [DataRow(9, 5, "C")]
    [DataRow(9, 6, "x")]
    [DataRow(257, 10, "C")]
    [DataRow(257, 11, "x")]
    public void Of_CallsALineFrequentByTheFilesLength(int length, int times, string expected)
    {
        string pattern = new string('u', length / 2) + "C" + new string('u', length / 2);

        Assert.AreEqual(expected, Settle(pattern, times).Substring(length / 2, 1));
    }

    [TestMethod]
    public void Of_ALineTheOtherFileHasOnceIsSearched() => Assert.AreEqual("uuukuuu", Settle("uuukuuu", times: 20));

    private static string Settle(string pattern, int times)
    {
        int[] lines = [.. pattern.Select(line => line == 'C' ? 1 : line == 'k' ? 2 : 0)];

        bool[] leftOut = LeftOutLines.Of(lines, [0, times, 1]);

        return string.Concat(pattern.Select((line, index) => line == 'C' && leftOut[index] ? 'x' : line));
    }
}
