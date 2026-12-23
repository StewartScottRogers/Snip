namespace Snip.Bat.Diagnostics;

[TestClass]
public sealed class BatPlatformTests
{
    [TestMethod]
    [DataRow("Windows 10 Pro", "22000", "Windows 11 Pro")]
    [DataRow("Windows 10 Pro", "21999", "Windows 10 Pro")]
    [DataRow("Windows 10 Pro", null, "Windows 10 Pro")]
    [DataRow("Windows Server 2025 Standard", "26100", "Windows Server 2025 Standard")]
    [DataRow(null, "26100", "Unknown")]
    public void WindowsName_RegistryValues_NameWindows11ByItsBuild(string? productName, string? build, string expected)
    {
        Assert.AreEqual(expected, BatPlatform.WindowsName(productName, build));
    }

    [TestMethod]
    [DataRow("PRETTY_NAME=\"Ubuntu 24.04.1 LTS\"\nNAME=\"Ubuntu\"\nVERSION_ID=\"24.04\"\nID=ubuntu\n", null, "Linux (Ubuntu 24.04)")]
    [DataRow("NAME=\"Arch Linux\"\r\nID=arch\r\n", null, "Linux (Arch Linux)")]
    [DataRow("ID=example\n", "DISTRIB_ID=Example\nDISTRIB_RELEASE=7\n", "Linux (Example 7)")]
    [DataRow("VERSION_ID=3\n", null, "Linux (unknown 3)")]
    [DataRow(null, null, "Linux")]
    public void LinuxName_ReleaseFiles_NameTheDistribution(string? osRelease, string? lsbRelease, string expected)
    {
        Assert.AreEqual(expected, BatPlatform.LinuxName(osRelease, lsbRelease));
    }

    [TestMethod]
    [DataRow("14.0.0", "macOS 14.0 Sonoma")]
    [DataRow("15.6.1", "macOS 15.6.1 Sequoia")]
    [DataRow("26.1", "macOS 26.1")]
    public void MacOsName_Version_AddsTheNameTheCrateKnows(string version, string expected)
    {
        Assert.AreEqual(expected, BatPlatform.MacOsName(Version.Parse(version)));
    }
}
