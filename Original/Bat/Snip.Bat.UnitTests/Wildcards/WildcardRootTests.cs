namespace Snip.Bat.Wildcards;

[TestClass]
public sealed class WildcardRootTests
{
    [TestMethod]
    [DataRow("*.txt", 0)]
    [DataRow("a:", 2)]
    [DataRow("1:*", 0)]
    [DataRow("C", 0)]
    [DataRow("C:*", 2)]
    [DataRow(@"C:\*", 3)]
    [DataRow("C:/*", 3)]
    [DataRow("/a*", 1)]
    [DataRow(@"\\", 1)]
    [DataRow(@"\\server", 1)]
    [DataRow(@"\\server\", 1)]
    [DataRow(@"\\\share\*", 1)]
    [DataRow(@"\\server\share\*", 15)]
    [DataRow("//server/share/*", 15)]
    [DataRow(@"\\server\sh?re", null, DisplayName = "a share alone, where bat panics")]
    [DataRow(@"\\.\pipe\*", null, DisplayName = "a device")]
    [DataRow(@"\\?\C:\*", 7)]
    [DataRow(@"\\?\C:", null)]
    [DataRow(@"\\?\UNC\server\share\*", null)]
    public void LengthOf_Pattern_IsThatOfItsRoot(string pattern, int? expected) => Assert.AreEqual(expected, WildcardRoot.LengthOf(pattern));
}
