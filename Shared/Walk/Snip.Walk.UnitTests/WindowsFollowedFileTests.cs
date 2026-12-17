namespace Snip.Walk;

[TestClass]
public sealed class WindowsFollowedFileTests
{
    [TestMethod]
    public void WithoutLengthLimit_ShortPath_IsUnchanged() =>
        Assert.AreEqual(@"C:\a", WindowsFollowedFile.WithoutLengthLimit(@"C:\a"));

    [TestMethod]
    [DataRow(@"C:\", @"\\?\C:\")]
    [DataRow(@"\\server\share\", @"\\?\UNC\server\share\")]
    [DataRow(@"\\?\C:\", @"\\?\C:\")]
    public void WithoutLengthLimit_LongPath_GetsThePrefixItsKindNeeds(string start, string expectedStart)
    {
        string rest = new('a', 300);

        Assert.AreEqual(expectedStart + rest, WindowsFollowedFile.WithoutLengthLimit(start + rest));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_MissingFile_ThrowsWithWindowsErrorTwo()
    {
        IOException thrown = Assert.ThrowsExactly<IOException>(() => WindowsFollowedFile.Read(Path.GetFullPath($"gone-{Guid.NewGuid()}")));

        Assert.AreEqual(unchecked((int)0x80070002), thrown.HResult);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_DeviceThatIsNotAFile_Throws() =>
        Assert.ThrowsExactly<IOException>(() => WindowsFollowedFile.Read(@"\\.\NUL"));
}
