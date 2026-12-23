namespace Snip.Miller;

[TestClass]
public sealed class MillerSystemTimeZonesTests
{
    [TestMethod]
    [DataRow("windows/amd64")]
    [DataRow("linux/amd64")]
    [DataRow("darwin/arm64")]
    public void FindTimeZone_Utc_IsFoundOnEveryPlatform(string platform)
    {
        Assert.AreSame(TimeZoneInfo.Utc, new MillerSystemTimeZones(platform).FindTimeZone("UTC"));
    }

    [TestMethod]
    [DataRow("Asia/Tokyo")]
    [DataRow("Etc/UTC")]
    [DataRow("utc")]
    [DataRow("Tokyo Standard Time")]
    [DataRow("No/Such_Zone")]
    public void FindTimeZone_AnyOtherNameOnWindows_IsNotFound(string name)
    {
        Assert.IsNull(new MillerSystemTimeZones("windows/amd64").FindTimeZone(name));
    }

    [TestMethod]
    [DataRow("linux/amd64", "Asia/Tokyo")]
    [DataRow("darwin/arm64", "Asia/Tokyo")]
    public void FindTimeZone_IanaNameElsewhere_GivesTheZone(string platform, string name)
    {
        Assert.AreEqual(TimeSpan.FromHours(9), new MillerSystemTimeZones(platform).FindTimeZone(name)?.BaseUtcOffset);
    }

    [TestMethod]
    [DataRow("linux/amd64", "asia/tokyo")]
    [DataRow("linux/amd64", "utc")]
    [DataRow("linux/amd64", "Tokyo Standard Time")]
    [DataRow("darwin/arm64", "Tokyo Standard Time")]
    [DataRow("linux/amd64", "No/Such_Zone")]
    public void FindTimeZone_NameTheDatabaseDoesNotHoldElsewhere_IsNotFound(string platform, string name)
    {
        Assert.IsNull(new MillerSystemTimeZones(platform).FindTimeZone(name));
    }

    /// <summary>.NET finds <c>asia/tokyo</c> once it has read <c>Asia/Tokyo</c>, whatever the file system, so each platform is asked for that first.</summary>
    [TestMethod]
    public void FindTimeZone_OtherLetterCaseOfAZoneAlreadyRead_IsFoundExceptOnLinux()
    {
        MillerSystemTimeZones linux = new("linux/amd64");
        MillerSystemTimeZones macOs = new("darwin/arm64");

        Assert.IsNotNull(linux.FindTimeZone("Asia/Tokyo"));
        Assert.IsNull(linux.FindTimeZone("asia/tokyo"));
        Assert.IsNotNull(macOs.FindTimeZone("asia/tokyo"));
    }
}
