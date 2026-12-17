using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins agate 1.14.2's <c>agate.csv.Sniffer.sniff</c> (<c>agate/csv_py3.py</c>).</summary>
[TestClass]
public sealed class AgateSnifferTests
{
    [TestMethod]
    public void Sniff_PipeSample_ChoosesPipe()
    {
        AgateSniffResult result = AgateSniffer.Sniff("a|b\n1|2\n");

        Assert.AreEqual("|", result.Dialect!.Delimiter);
        Assert.AreEqual("\"", result.Dialect.QuoteChar);
        Assert.IsNull(result.Warning);
    }

    [TestMethod]
    public void Sniff_LettersOnly_GivesNoDialectAndAgatesWarning()
    {
        AgateSniffResult result = AgateSniffer.Sniff("abc\nabc\n");

        Assert.IsNull(result.Dialect);
        Assert.AreEqual("Error sniffing CSV dialect: Could not determine delimiter", result.Warning);
    }

    [TestMethod]
    public void PossibleDelimiters_AreAgatesList()
    {
        CollectionAssert.AreEqual(new[] { ',', '\t', ';', ' ', ':', '|' }, AgateSniffer.PossibleDelimiters.ToArray());
    }
}
