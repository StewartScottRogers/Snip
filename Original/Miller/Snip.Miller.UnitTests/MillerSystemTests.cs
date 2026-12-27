using Snip.Cancellation;

namespace Snip.Miller;

[TestClass]
public sealed class MillerSystemTests
{
    [TestMethod]
    [DataRow("win-x64", "windows/amd64")]
    [DataRow("linux-arm64", "linux/arm64")]
    [DataRow("osx-arm64", "darwin/arm64")]
    [DataRow("win-x86", "windows/386")]
    public void GoPlatformName_RuntimeIdentifier_GivesGosName(string runtimeIdentifier, string expected)
    {
        Assert.AreEqual(expected, MillerSystem.GoPlatformName(runtimeIdentifier));
    }

    [TestMethod]
    public void ForOneRun_UsesTheRealSurroundings()
    {
        using CancellableCalls calls = new(CancellationToken.None);
        MillerSystem system = MillerSystem.ForOneRun(calls);

        Assert.IsInstanceOfType<MillerDiskFiles>(system.Files);
        Assert.AreSame(TimeProvider.System, system.Clock);
        StringAssert.Contains(system.Platform, "/");
    }

    /// <summary>The variables are those of the run's own copy, so the process's are not touched.</summary>
    [TestMethod]
    public void ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables()
    {
        using ZoneFolder folder = new();
        folder.Add("Snip/Test", TzifFixture.Kolkata);
        using CancellableCalls calls = new(CancellationToken.None);
        MillerSystem system = MillerSystem.ForOneRun(calls);
        system.Environment.Set("ZONEINFO", folder.Root);

        Assert.IsNotNull(system.TimeZones.FindDatabaseZone("Snip/Test"));
    }
}
