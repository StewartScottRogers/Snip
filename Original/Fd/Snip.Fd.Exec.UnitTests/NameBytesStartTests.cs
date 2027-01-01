using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>Names that are not UTF-8 reach the program as they are; FdNameBytesExecDifferentialTests run it on Linux (ADR-0469, ADR-0563).</summary>
[TestClass]
public sealed class NameBytesStartTests
{
    // PathBytes holds the byte FF, which is not UTF-8, as this.
    private const string ByteFf = "\uDCFF";

    [TestMethod]
    public void For_ArgumentNotUtf8_OnUnix_GivesTheProgramItself()
    {
        UnixSpawnRequest request = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnUnix("/b", "/b/tool")).Start!.WithUnixSpawn!;

        Assert.AreEqual("/b/tool", request.Path);
        CollectionAssert.AreEqual(new[] { "tool", "bad" + ByteFf }, request.Arguments.ToArray());
    }

    [TestMethod]
    public void For_HalfASurrogatePair_OnWindows_StartsTheProgramItself()
    {
        (PreparedStart? start, _) = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.exe"));

        Assert.AreEqual(@"C:\b\tool.exe", start!.WithWindowsSpawn!.Path);
        Assert.AreEqual("\"tool\" bad" + ByteFf, start.WithWindowsSpawn.CommandLine);
    }

    [TestMethod]
    public void CostOf_ByteNotUtf8_CountsOneByte() =>
        Assert.AreEqual(1 + BatchCommandLineLimit.ArgumentOverhead, BatchCommandLineLimit.CostOf([ByteFf]));
}
