using System.Text;

namespace Snip.Conformance;

[TestClass]
public sealed class ProcessResultComparerTests
{
    [TestMethod]
    public void DescribeDifferences_AllIdentical_IsEmpty()
    {
        Assert.AreEqual(string.Empty, ProcessResultComparer.DescribeDifferences(Result(1, "a\n", "e"), Result(1, "a\n", "e")));
    }

    [TestMethod]
    public void DescribeDifferences_ExitCode_NamesBoth()
    {
        Assert.AreEqual("exit code: upstream 0, snip 2\n", ProcessResultComparer.DescribeDifferences(Result(0, "a", "e"), Result(2, "a", "e")));
    }

    [TestMethod]
    public void DescribeDifferences_ChangedMiddleLine_ShowsOnlyThatLine()
    {
        string report = ProcessResultComparer.DescribeDifferences(Result(0, "a\nb\nc\n"), Result(0, "a\nB\nc\n"));

        Assert.AreEqual("stdout: upstream 6 bytes, snip 6 bytes, first difference at byte 2, line 2\n  - b\\n\n  + B\\n\n", report);
    }

    [TestMethod]
    public void DescribeDifferences_RepeatedLineMissing_ShowsItOnce()
    {
        string report = ProcessResultComparer.DescribeDifferences(Result(0, "a\na\n"), Result(0, "a\n"));

        Assert.AreEqual("stdout: upstream 4 bytes, snip 2 bytes, first difference at byte 2, line 2\n  - a\\n\n", report);
    }

    [TestMethod]
    public void DescribeDifferences_StandardErrorLineEndings_ShowsThemEscaped()
    {
        string report = ProcessResultComparer.DescribeDifferences(Result(0, "", "x\n"), Result(0, "", "x\r\n"));

        Assert.AreEqual("stderr: upstream 2 bytes, snip 3 bytes, first difference at byte 1, line 1\n  - x\\n\n  + x\\r\\n\n", report);
    }

    [TestMethod]
    public void DescribeDifferences_MissingFinalLineFeedAndUnprintableBytes_ShowsThemEscaped()
    {
        string report = ProcessResultComparer.DescribeDifferences(Result(0, "\t\\ ~\u001b\u007f\u00e9\n"), Result(0, "\t\\ ~\u001b\u007f\u00e9"));

        Assert.AreEqual(
            "stdout: upstream 9 bytes, snip 8 bytes, first difference at byte 8, line 1\n"
            + "  - \\t\\\\ ~\\x1b\\x7f\\xc3\\xa9\\n\n  + \\t\\\\ ~\\x1b\\x7f\\xc3\\xa9\n",
            report);
    }

    [TestMethod]
    public void DescribeDifferences_MoreLinesThanTheLimit_CountsTheRest()
    {
        string lines = string.Concat(Enumerable.Repeat("a\n", ProcessResultComparer.ShownLineLimit + 3));

        string report = ProcessResultComparer.DescribeDifferences(Result(0, lines), Result(0, ""));

        Assert.AreEqual(
            "stdout: upstream 46 bytes, snip 0 bytes, first difference at byte 0, line 1\n"
            + string.Concat(Enumerable.Repeat("  - a\\n\n", ProcessResultComparer.ShownLineLimit)) + "  - ... 3 more lines\n",
            report);
    }

    private static ProcessResult Result(int exitCode, string output, string error = "") =>
        new(exitCode, Encoding.UTF8.GetBytes(output), Encoding.UTF8.GetBytes(error));
}
