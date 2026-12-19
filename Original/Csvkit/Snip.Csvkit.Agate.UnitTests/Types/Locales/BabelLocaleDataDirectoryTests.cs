using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins how the running platform treats Babel's data directory.</summary>
[TestClass]
public sealed class BabelLocaleDataDirectoryTests
{
    /// <summary>Windows is Windows and ignores case; macOS ignores case; Linux does neither.</summary>
    [TestMethod]
    public void Current_RunningPlatform_MatchesOperatingSystem()
    {
        BabelLocaleDataDirectory current = BabelLocaleDataDirectory.Current;

        Assert.AreEqual(OperatingSystem.IsWindows(), current.IsWindows);
        Assert.AreEqual(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS(), current.IgnoresCase);
    }
}
