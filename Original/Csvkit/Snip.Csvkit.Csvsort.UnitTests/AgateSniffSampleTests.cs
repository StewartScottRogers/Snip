using System.Numerics;

namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary>The sample <c>Table.from_csv</c> sniffs (<c>agate/table/from_csv.py</c> lines 63-80).</summary>
[TestClass]
public sealed class AgateSniffSampleTests
{
    [TestMethod]
    public void Take_NoLimit_TakesAllThatIsLeft()
    {
        string sample = AgateSniffSample.Take(["#\n", "a,b\n", "1,2\n"], 1, isStandardInput: true, sniffLimit: null);

        Assert.AreEqual("a,b\n1,2\n", sample);
    }

    [TestMethod]
    public void Take_FileAfterSkippedLines_ReadsTheNextCharacters()
    {
        string sample = AgateSniffSample.Take(["#\n", "a,b\n", "1,2\n"], 1, isStandardInput: false, sniffLimit: new BigInteger(5));

        Assert.AreEqual("a,b\n1", sample);
    }

    [TestMethod]
    public void Take_Limit_CountsCodePoints()
    {
        string sample = AgateSniffSample.Take(["\U0001F600\U0001F601x"], 0, isStandardInput: false, sniffLimit: new BigInteger(2));

        Assert.AreEqual("\U0001F600\U0001F601", sample);
    }

    [TestMethod]
    public void Take_StandardInputWithoutSkippedLines_PeeksFromTheStart()
    {
        string sample = AgateSniffSample.Take(["a,b\n", "1,2\n"], 0, isStandardInput: true, sniffLimit: new BigInteger(1024));

        Assert.AreEqual("a,b\n1,2\n", sample);
    }

    [TestMethod]
    public void Take_ShortStandardInputAfterSkippedLines_PeeksNothing()
    {
        string sample = AgateSniffSample.Take(["#\n", "a,b\n"], 1, isStandardInput: true, sniffLimit: new BigInteger(1024));

        Assert.AreEqual(string.Empty, sample);
    }

    [TestMethod]
    public void Take_LongStandardInputAfterSkippedLines_PeeksFromTheNextChunk()
    {
        string skipped = new string('#', 8190) + "\n";
        string after = "\u00E9" + new string('x', 10) + "\n";

        string sample = AgateSniffSample.Take([skipped, after, "a;b\n"], 1, isStandardInput: true, sniffLimit: new BigInteger(1024));

        Assert.AreEqual(new string('x', 10) + "\na;b\n", sample);
    }
}
