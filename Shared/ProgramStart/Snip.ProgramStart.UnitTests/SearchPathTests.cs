namespace Snip.ProgramStart;

[TestClass]
public sealed class SearchPathTests
{
    [TestMethod]
    [DataRow(@"C:\a;;C:\b\", @"C:\a||C:\b\")]
    [DataRow(@"""C:\a;b"";C:\c", @"C:\a;b|C:\c")]
    [DataRow(@"C:\""a;b""\d", @"C:\a;b\d")]
    [DataRow("", "")]
    public void Split_OnWindows_KeepsWhatIsBetweenQuotationMarksTogether(string searchPath, string expected) =>
        Assert.AreEqual(expected, string.Join('|', SearchPath.Split(searchPath, isWindows: true)));

    [TestMethod]
    [DataRow("/a::/b:", "/a||/b|")]
    [DataRow("\"/a\"", "\"/a\"")]
    public void Split_Elsewhere_SplitsAtEveryColon(string searchPath, string expected) =>
        Assert.AreEqual(expected, string.Join('|', SearchPath.Split(searchPath, isWindows: false)));
}
