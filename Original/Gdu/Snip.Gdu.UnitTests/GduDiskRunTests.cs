using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class GduDiskRunTests
{
    [TestMethod]
    [DataRow(true, false, "")]
    [DataRow(false, true, "")]
    [DataRow(true, true, "n")]
    [DataRow(false, true, "i")]
    [DataRow(true, true, "iv")]
    [DataRow(true, true, "io")]
    [DataRow(true, true, "iP")]
    [DataRow(true, true, "ip")]
    [DataRow(true, true, "is")]
    [DataRow(true, true, "it")]
    [DataRow(true, false, "v")]
    public void RunsNonInteractively_Options_DecidesAsGdu(bool expected, bool terminal, string set)
    {
        GduOptions options = new()
        {
            NonInteractive = set.Contains('n'),
            Interactive = set.Contains('i'),
            Version = set.Contains('v'),
            OutputFile = set.Contains('o') ? "x.json" : "",
            NoPrefix = set.Contains('P'),
            NoProgress = set.Contains('p'),
            Summarize = set.Contains('s'),
            Top = set.Contains('t') ? 1 : 0,
        };

        Assert.AreEqual(expected, GduDiskRun.RunsNonInteractively(options, terminal));
    }
}
