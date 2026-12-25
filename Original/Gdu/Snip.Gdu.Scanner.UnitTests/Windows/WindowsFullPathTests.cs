namespace Snip.Gdu.Scanner.Windows;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsFullPathTests
{
    /// <summary>The first is there on most systems, with short names on its disk: .NET makes a long name of it.</summary>
    [TestMethod]
    [DataRow(@"C:\PROGRA~1", @"C:\PROGRA~1")]
    [DataRow(@"C:\PROGRA~1\none\..\.\x/y", @"C:\PROGRA~1\x\y")]
    [DataRow(@"C:\a\name. ", @"C:\a\name")]
    [DataRow(@"\\server\share\LONGNA~1\a", @"\\server\share\LONGNA~1\a")]
    [DataRow(@"\\?\C:\LONGNA~1\name.", @"\\?\C:\LONGNA~1\name.")]
    [DataRow("NUL", @"\\.\NUL")]
    public void Of_Path_IsCleanWithItsShortNames(string path, string expected) => Assert.AreEqual(expected, WindowsFullPath.Of(path));

    [TestMethod]
    [DataRow(255)]
    [DataRow(256)]
    [DataRow(257)]
    [DataRow(5000)]
    public void Of_PathOfAnyLength_IsWhole(int nameLength)
    {
        string path = @"C:\" + new string('n', nameLength);

        Assert.AreEqual(path, WindowsFullPath.Of(path));
    }

    [TestMethod]
    public void Of_RelativePath_IsInTheWorkingDirectory() =>
        Assert.AreEqual(WindowsFullPath.Of(".") + @"\LONGNA~1", WindowsFullPath.Of("LONGNA~1"));
}
