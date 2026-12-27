namespace Snip.Walk;

// ADR-0397: a folder is listed as name\*, so Windows keeps a space at the end of its name and drops a dot.
[TestClass]
public sealed class ListedPathTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\t\a", @"\\?\C:\t\a")]
    [DataRow(@"C:\t\a.", @"\\?\C:\t\a.")]
    [DataRow(@"C:\t\a. .", @"\\?\C:\t\a. .")]
    [DataRow(@"C:\t.\a ", @"\\?\C:\t\a ")]
    [DataRow(@"C:\t \NUL", @"\\?\C:\t \NUL")]
    [DataRow(@"C:\a ", @"\\?\C:\a ")]
    [DataRow(@"\\server\share\t.\a.", @"\\?\UNC\server\share\t\a.")]
    [DataRow(@"\\.\C:\t\a.", @"\\?\C:\t\a.")]
    [DataRow(@"\\?\C:\t.\a.", @"\\?\C:\t.\a.")]
    public void OfEntry_OnWindows_KeepsTheNameItsFolderLists(string path, string expected) => Assert.AreEqual(expected, ListedPath.OfEntry(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\t\e ", @"\\?\C:\t\e \")]
    [DataRow(@"C:\t\d.", @"\\?\C:\t\d\")]
    [DataRow(@"C:\t\d.\", @"\\?\C:\t\d\")]
    [DataRow(@"C:\", @"\\?\C:\")]
    [DataRow(@"\\server\share\e ", @"\\?\UNC\server\share\e \")]
    [DataRow(@"\\?\C:\t\d.", @"\\?\C:\t\d.")]
    public void OfFolder_OnWindows_KeepsASpaceAndDropsADot(string path, string expected) => Assert.AreEqual(expected, ListedPath.OfFolder(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\t\a. ", @"\\?\C:\t\a")]
    [DataRow(@"C:\t.\e \a", @"\\?\C:\t\e \a")]
    [DataRow(@"\\?\C:\t\a.", @"\\?\C:\t\a.")]
    public void OfPlainPath_OnWindows_IsTheFileWindowsFinds(string path, string expected) => Assert.AreEqual(expected, ListedPath.OfPlainPath(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("e ", @"C:\w\e ")]
    [DataRow("d.", @"C:\w\d")]
    [DataRow(".", @"C:\w")]
    [DataRow("..", @"C:\")]
    [DataRow("", @"C:\w")]
    [DataRow(@"s/e ", @"C:\w\s\e ")]
    [DataRow(@"\\?\C:\t\e ", @"\\?\C:\t\e ")]
    public void OfRoot_OnWindows_KeepsASpaceAndDropsADot(string path, string expected) =>
        Assert.AreEqual(expected, ListedPath.OfRoot(path, @"C:\w", isWindows: true));

    [TestMethod]
    [DataRow("e ", true)]
    [DataRow("d.", true)]
    [DataRow("e", false)]
    [DataRow("", false)]
    public void OfIgnoreRoot_NameEndingInASpaceOrADot_EndsInASeparator(string root, bool gainsOne) =>
        Assert.AreEqual(gainsOne ? root + Path.DirectorySeparatorChar : root, ListedPath.OfIgnoreRoot(root));

    // C: is the working directory's own drive here, so C:s starts from it whatever the process's current folder is.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("C:", @"C:\w")]
    [DataRow("c:s", @"c:\w\s")]
    [DataRow(@"C:\", @"C:\")]
    [DataRow(@"\s", @"C:\s")]
    [DataRow("s", @"C:\w\s")]
    public void FromWorkingDirectory_PathOnItsDriveOnWindows_StartsFromIt(string path, string expected) =>
        Assert.AreEqual(expected, ListedPath.FromWorkingDirectory(path, @"C:\w"), ignoreCase: true);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("", "")]
    [DataRow("s", @"\s")]
    [DataRow("s ", @"\s ")]
    [DataRow("s.", @"\s")]
    public void OfRoot_OnAnotherDriveThanTheWorkingDirectory_StartsFromThatDrivesCurrentFolder(string name, string expected)
    {
        string current = Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory);
        string workingDirectory = current.StartsWith("C:", StringComparison.OrdinalIgnoreCase) ? @"D:\w" : @"C:\w";

        string fullPath = ListedPath.OfRoot(current[..2] + name, workingDirectory, isWindows: true);

        Assert.AreEqual(current + expected, fullPath);
    }

    [TestMethod]
    public void EveryForm_Elsewhere_IsThePath()
    {
        Assert.AreEqual("/t./a.", ListedPath.OfEntry("/t./a.", isWindows: false));
        Assert.AreEqual("/t/e ", ListedPath.OfFolder("/t/e ", isWindows: false));
        Assert.AreEqual("/t/a.", ListedPath.OfPlainPath("/t/a.", isWindows: false));
        string root = Path.Join(Path.GetTempPath(), "e");
        Assert.AreEqual(root, ListedPath.OfRoot(root, Path.GetTempPath(), isWindows: false));
    }
}
