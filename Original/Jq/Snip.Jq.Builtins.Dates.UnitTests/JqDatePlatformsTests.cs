namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>Which jq release build's answers each runtime identifier picks.</summary>
[TestClass]
public sealed class JqDatePlatformsTests
{
    [TestMethod]
    [DataRow("win-x64", "Windows")]
    [DataRow("win-arm64", "Windows")]
    [DataRow("osx-arm64", "MacOS")]
    [DataRow("osx-x64", "MacOSX64")]
    [DataRow("linux-x64", "Linux")]
    [DataRow("linux-musl-arm64", "Linux")]
    [DataRow("freebsd-x64", "Linux")]
    public void FromRuntimeIdentifier_EachSystem_PicksItsBuild(string runtimeIdentifier, string expected)
    {
        Assert.AreEqual(expected, JqDatePlatforms.FromRuntimeIdentifier(runtimeIdentifier).ToString());
    }

    [TestMethod]
    public void FromRuntimeIdentifier_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqDatePlatforms.FromRuntimeIdentifier(null!));
    }
}
