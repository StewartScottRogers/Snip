namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>
/// agate 1.14.2's <c>Table</c> through in2csv: <c>utils.deduplicate</c> (<c>agate/utils.py</c> lines 253-292), letter
/// names (<c>table/__init__.py</c> lines 81-91) and each type's <c>csvify</c>.
/// </summary>
[TestClass]
public sealed class AgateTableTests
{
    [TestMethod]
    public void Run_TimeDeltaAndDateTime_WriteTheirStrAndIsoformat()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-f", "csv", "-y", "0"], "t,dt\n1 day,2020-01-02 03:04:05\n");

        Assert.AreEqual("t,dt\n\"1 day, 0:00:00\",2020-01-02T03:04:05\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_RepeatedName_CountsUpPastTakenNames()
    {
        (int exitCode, string output, _) = In2csvRunner.Run(["-f", "csv", "-y", "0"], "a,a_2,a,a\nx,q,z,w\n");

        Assert.AreEqual("a,a_2,a_3,a_4\nx,q,z,w\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_OneLetterName_WarnsWithAOneItemTuple()
    {
        (_, string output, string error) = In2csvRunner.Run(["-f", "csv", "-y", "0"], "\nx\n");

        Assert.AreEqual("a\nx\n", output);
        Assert.Contains("Column names not specified. \"('a',)\" will be used as names.", error);
    }

    [TestMethod]
    public void Run_NumericHeaderUnderQuoteNonNumeric_IsRefused()
    {
        (int exitCode, _, string error) = In2csvRunner.Run(["-f", "csv", "-y", "0", "-u", "2"], "1,\"b\"\n");

        Assert.AreEqual("ValueError: Column names must be strings or None.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_ZeroHeaderUnderQuoteNonNumeric_IsUnnamed()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-f", "csv", "-y", "0", "-u", "2"], "0,\"b\"\n\"x\",\"q\"\n");

        Assert.AreEqual("a,b\nx,q\n", output);
        Assert.Contains("Column 0 has no name. Using \"a\".", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_ShortRow_IsPaddedWithNone()
    {
        (_, string output, _) = In2csvRunner.Run(["-f", "csv", "-y", "0"], "a,b\nx\n");

        Assert.AreEqual("a,b\nx,\n", output);
    }
}
