using System.Security.Cryptography;
using System.Text;

namespace Snip.Bat.Cache;

/// <summary><c>snip view cache</c>. Its help is pinned by the length and SHA-256 of the bytes the pinned bat 0.27.0 (Windows
/// x64) printed to a file, and the messages of <c>--clear</c> as it printed them, measured 2026-12-22.</summary>
[TestClass]
public sealed class BatCacheRunTests
{
    [TestMethod]
    [DataRow("cache", 638, "cb78307e6c6e69502a588ab269b4a98189eb2756ab2291e8b25158b75b939f15")]
    [DataRow("cache -h", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache -ch", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache -h --help", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache --help", 722, "aa2a9f22262c2f77bfdab99fac24f73c94712cb6a3e678767a165800767fc921")]
    [DataRow("cache --clear --help --bogus", 722, "aa2a9f22262c2f77bfdab99fac24f73c94712cb6a3e678767a165800767fc921")]
    public void Run_NoArgumentsOrHelp_PrintsBatsHelpAndChangesNothing(string arguments, int length, string sha256)
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run(arguments.Split(' '));

        // The binary measured is bat.exe; elsewhere the usage line says bat.
        byte[] measured = Encoding.UTF8.GetBytes(result.Output.Replace($"Usage: {BatCommand.ProgramName} cache ", "Usage: bat.exe cache ", StringComparison.Ordinal));
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Error);
        Assert.HasCount(length, measured);
        Assert.AreEqual(sha256, Convert.ToHexStringLower(SHA256.HashData(measured)));
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_ClearWithoutACache_SaysNothingIsPresentAndDeletesNothing()
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run("cache", "--clear");

        Assert.AreEqual(
            new BatRunResult(0, "Clearing theme set cache ... skipped (not present)\nClearing syntax set cache ... skipped (not present)\nClearing metadata file ... skipped (not present)\n", string.Empty),
            result);
        Assert.IsEmpty(system.UserFiles.Changes);
    }
}
