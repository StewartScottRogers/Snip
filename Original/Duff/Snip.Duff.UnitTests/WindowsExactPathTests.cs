namespace Snip.Duff;

// ADR-0382: Windows changes nothing in a path behind \\?\, so the rest is worked out before it.
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsExactPathTests
{
    [TestMethod]
    [DataRow(@"C:\d\a.", @"\\?\C:\d\a.")]
    [DataRow(@"C:\d\a ", @"\\?\C:\d\a ")]
    [DataRow(@"C:\d.\e \a", @"\\?\C:\d.\e \a")]
    [DataRow(@"C:\d\NUL", @"\\?\C:\d\NUL")]
    [DataRow(@"C:\d\a:s", @"\\?\C:\d\a:s")]
    [DataRow(@"C:/d\.//a...", @"\\?\C:\d\a...")]
    [DataRow(@"C:\d.\..\a.", @"\\?\C:\a.")]
    [DataRow(@"C:\..\..\a", @"\\?\C:\a")]
    [DataRow(@"C:\d\e\..\..\a", @"\\?\C:\a")]
    [DataRow(@"C:\", @"\\?\C:\")]
    [DataRow(@"C:/", @"\\?\C:\")]
    [DataRow(@"C:\d\", @"\\?\C:\d\")]
    [DataRow(@"C://a", @"\\?\C:\a")]
    public void Of_FullPath_KeepsEveryNameAsItIs(string path, string expected) =>
        Assert.AreEqual(expected, WindowsExactPath.Of(path));

    [TestMethod]
    [DataRow(@"\\server\share\d\a.", @"\\?\UNC\server\share\d\a.")]
    [DataRow("//server/share/a ", @"\\?\UNC\server\share\a ")]
    [DataRow(@"\\server\share\..\a", @"\\?\UNC\server\share\a")]
    [DataRow(@"\\server\share", @"\\?\UNC\server\share")]
    [DataRow(@"\\?\UNC\server\share/d/../a.", @"\\?\UNC\server\share\a.")]
    public void Of_NetworkPath_StaysOnItsShare(string path, string expected) =>
        Assert.AreEqual(expected, WindowsExactPath.Of(path));

    [TestMethod]
    [DataRow(@"\\?\C:\d/./e/../a.", @"\\?\C:\d\a.")]
    [DataRow(@"\\.\C:\d\a.", @"\\?\C:\d\a.")]
    [DataRow("//?/C:/d/a.", @"\\?\C:\d\a.")]
    [DataRow(@"\??\C:\d\a.", @"\\?\C:\d\a.")]
    public void Of_DevicePath_TakesTheSamePrefix(string path, string expected) =>
        Assert.AreEqual(expected, WindowsExactPath.Of(path));

    [TestMethod]
    public void Of_RelativePath_StartsFromTheCurrentDirectory()
    {
        string current = @"\\?\" + Environment.CurrentDirectory.TrimEnd('\\');

        Assert.AreEqual(current + @"\a.", WindowsExactPath.Of("a."));
        Assert.AreEqual(current + @"\d \a", WindowsExactPath.Of("./d /a"));
        Assert.AreEqual(current + @"\ ", WindowsExactPath.Of(" "));
        Assert.AreEqual(current + @"\NUL", WindowsExactPath.Of("NUL"));
    }

    [TestMethod]
    public void Of_PathWithoutItsDriveOrDirectory_StartsFromTheCurrentOne()
    {
        string current = Environment.CurrentDirectory;

        Assert.AreEqual($@"\\?\{current[..2]}\d\a.", WindowsExactPath.Of(@"\d\a."));
        Assert.AreEqual($@"\\?\{current.TrimEnd('\\')}\a.", WindowsExactPath.Of(current[..2] + "a."));
    }
}
