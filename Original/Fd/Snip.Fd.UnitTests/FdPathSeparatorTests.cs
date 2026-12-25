namespace Snip.Fd;

/// <summary>Which separator fd 10.5.2 writes, and its error for one it refuses, measured on Windows; elsewhere as its source says.</summary>
[TestClass]
public sealed class FdPathSeparatorTests
{
    [TestMethod]
    [DataRow(null, null, true, null)]
    [DataRow(null, "", true, null)]
    [DataRow(null, "MINGW64", true, "/")]
    [DataRow(null, "x", true, "/")]
    [DataRow("\\", "x", true, "\\")]
    [DataRow("", "x", true, "")]
    [DataRow("+", null, true, "+")]
    [DataRow(null, "x", false, null)]
    [DataRow("+", "x", false, "+")]
    public void Choose_GivenAndMsystem_PrefersTheOptionThenASlashInMsys(string? given, string? msystem, bool isWindows, string? expected) =>
        Assert.AreEqual(expected, FdPathSeparator.Choose(given, name => name == "MSYSTEM" ? msystem : null, isWindows));

    [TestMethod]
    [DataRow("//", 2)]
    [DataRow("é", 2)]
    [DataRow("ab=", 3)]
    public void DescribeRefusal_LongerThanOneByteOnWindows_IsFdsError(string separator, int bytes) =>
        Assert.AreEqual(
            $"[fd error]: A path separator must be exactly one byte, but the given separator is {bytes} bytes: '{separator}'.\n" +
            "In some shells on Windows, '/' is automatically expanded. Try to use '//' instead.\n",
            FdPathSeparator.DescribeRefusal(separator, isWindows: true));

    [TestMethod]
    [DataRow(null, true)]
    [DataRow("", true)]
    [DataRow("/", true)]
    [DataRow("//", false)]
    public void DescribeRefusal_SeparatorFdTakes_IsNull(string? separator, bool isWindows) =>
        Assert.IsNull(FdPathSeparator.DescribeRefusal(separator, isWindows));
}
