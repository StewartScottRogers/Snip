namespace Snip.Csvkit.Csvstack.UnitTests;

/// <summary>
/// The group <c>--filenames</c> gives a path, measured from CPython 3.14.11's <c>ntpath.basename</c> and
/// <c>posixpath.basename</c>, which csvkit 2.2.0 calls as <c>os.path.basename</c> (csvstack.py line 119).
/// </summary>
[TestClass]
public sealed class CsvstackStackerTests
{
    [TestMethod]
    [DataRow(@"data\one.csv", "one.csv", @"data\one.csv", DisplayName = "Backslash")]
    [DataRow("data/one.csv", "one.csv", "one.csv", DisplayName = "Slash")]
    [DataRow(@"a\b/one.csv", "one.csv", "one.csv", DisplayName = "Mixed separators, slash last")]
    [DataRow(@"a/b\one.csv", "one.csv", @"b\one.csv", DisplayName = "Mixed separators, backslash last")]
    [DataRow(@"data\", "", @"data\", DisplayName = "Trailing backslash")]
    [DataRow("data//", "", "", DisplayName = "Trailing slashes")]
    [DataRow("C:one.csv", "one.csv", "C:one.csv", DisplayName = "Drive-relative")]
    [DataRow(@"C:d\one.csv", "one.csv", @"C:d\one.csv", DisplayName = "Drive-relative with a directory")]
    [DataRow(@"C:\one.csv", "one.csv", @"C:\one.csv", DisplayName = "Drive root")]
    [DataRow("C:", "", "C:", DisplayName = "Drive alone")]
    [DataRow("ab:one.csv", "ab:one.csv", "ab:one.csv", DisplayName = "Two letters are not a drive")]
    [DataRow(@"\\srv\share\one.csv", "one.csv", @"\\srv\share\one.csv", DisplayName = "UNC share")]
    [DataRow("//srv/share/d/one.csv", "one.csv", "one.csv", DisplayName = "UNC share with slashes")]
    [DataRow(@"\\srv\one.csv", "", @"\\srv\one.csv", DisplayName = "UNC share with nothing after it")]
    [DataRow(@"\\?\C:\d\one.csv", "one.csv", @"\\?\C:\d\one.csv", DisplayName = "Extended-length drive")]
    [DataRow(@"\\?\C:one.csv", "", @"\\?\C:one.csv", DisplayName = "Extended-length drive without a root")]
    [DataRow(@"\\?\UNC\srv\share\one.csv", "one.csv", @"\\?\UNC\srv\share\one.csv", DisplayName = "Extended-length UNC share")]
    [DataRow(@"\\?\unc\srv\share", "", @"\\?\unc\srv\share", DisplayName = "Extended-length UNC share alone")]
    [DataRow(@"data\one.csv:stream", "one.csv:stream", @"data\one.csv:stream", DisplayName = "Alternate data stream")]
    [DataRow("C:a.csv:s", "a.csv:s", "C:a.csv:s", DisplayName = "Drive-relative alternate data stream")]
    [DataRow("d\\a\nb.csv", "a\nb.csv", "d\\a\nb.csv", DisplayName = "Line feed in the name")]
    [DataRow("a\n/b\r.csv", "b\r.csv", "b\r.csv", DisplayName = "Carriage return in the name")]
    [DataRow("d\\\u0001.csv", "\u0001.csv", "d\\\u0001.csv", DisplayName = "Control character in the name")]
    [DataRow("<stdin>", "<stdin>", "<stdin>", DisplayName = "Standard input's name")]
    public void Basename_Path_IsNamedAsThePlatformsCPythonDoes(string path, string onWindows, string elsewhere)
    {
        Assert.AreEqual(onWindows, CsvstackStacker.Basename(path, windowsPaths: true));
        Assert.AreEqual(elsewhere, CsvstackStacker.Basename(path, windowsPaths: false));
    }
}
