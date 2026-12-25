namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class UnusablePathTests
{
    [TestMethod]
    [DataRow(" ", true, "The system cannot find the path specified.")]
    [DataRow("   ", true, "The system cannot find the path specified.")]
    [DataRow(" ", false, null)]
    [DataRow("", true, null)]
    [DataRow(" a", true, null)]
    [DataRow("\t", true, null)]
    [DataRow("a\0b", true, "invalid argument")]
    [DataRow("a\0b", false, "invalid argument")]
    [DataRow("\0", false, "invalid argument")]
    public void ReasonFor_Path_IsGosReasonWhenNoFileCanHaveIt(string path, bool windows, string? expected) =>
        Assert.AreEqual(expected, UnusablePath.ReasonFor(path, windows));

    [TestMethod]
    public void ReasonFor_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => UnusablePath.ReasonFor(null!, windows: false));
}
