namespace Snip.Miller;

/// <summary>Folders in a dictionary. Only Windows has these paths, and <c>snip data</c> expands wildcards there alone.</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class GoGlobTests
{
    private static readonly Dictionary<string, string[]> Folders = new(StringComparer.Ordinal)
    {
        ["."] = ["one", "b.csv", "two", "é.csv", "a.csv", "B.csv", "\U0001F600.csv", "\uFF5E.csv", "a.txt"],
        ["one"] = ["c.csv", "deep"],
        ["one/."] = ["c.csv"],
        ["two"] = ["c.csv", "deep"],
        [@"one\deep"] = ["d.csv"],
        [@"two\deep"] = ["d.csv"],
        [".."] = ["up.csv"],
        ["/"] = ["root.csv"],
        [@"\"] = ["root.csv"],
        ["C:."] = ["current.csv"],
        [@"C:\"] = ["drive.csv"],
        [@"\\server\share\"] = ["net.csv"],
        [@"\\server\share\x"] = ["net.csv"],
        [@"\\?\C:\"] = ["device.csv"],
    };

    [TestMethod]
    [DataRow("*.csv", "B.csv|a.csv|b.csv|é.csv|\uFF5E.csv|\U0001F600.csv", DisplayName = "in the order of their UTF-8 bytes")]
    [DataRow("one/*.csv", @"one\c.csv")]
    [DataRow(@"one\*.csv", @"one\c.csv")]
    [DataRow("one/./*.csv", @"one\c.csv")]
    [DataRow("*/c.csv", @"one\c.csv|two\c.csv")]
    [DataRow("[ot]*/d*/*", @"one\deep\d.csv|two\deep\d.csv")]
    [DataRow("../*", @"..\up.csv")]
    [DataRow("/*", @"\root.csv")]
    [DataRow(@"\*", @"\root.csv")]
    [DataRow("C:*", "C:current.csv")]
    [DataRow(@"C:\*", @"C:\drive.csv")]
    [DataRow(@"\\server\share\*", @"\\server\share\net.csv")]
    [DataRow(@"\\server\share\x\*", @"\\server\share\x\net.csv")]
    [DataRow(@"\\?\C:\*", @"\\?\C:\device.csv")]
    public void Expand_Pattern_GivesTheMatchingPathsAsGoWritesThem(string pattern, string expected) =>
        Assert.AreEqual(expected, string.Join('|', Expand(pattern)));

    [TestMethod]
    [DataRow("a.csv", DisplayName = "no wildcard")]
    [DataRow("", DisplayName = "empty")]
    [DataRow("*.none", DisplayName = "no match")]
    [DataRow("nodir/*", DisplayName = "no such folder")]
    [DataRow("[a", DisplayName = "malformed class")]
    [DataRow("[a/*", DisplayName = "malformed class in the folder")]
    [DataRow("a*[b", DisplayName = "malformed class seen at the first name it is tried on")]
    [DataRow("*/a*[b", DisplayName = "malformed class not seen in folders without such a name")]
    public void Expand_NothingToExpand_GivesNone(string pattern) => Assert.IsEmpty(Expand(pattern));

    private static IReadOnlyList<string> Expand(string pattern) => GoGlob.Expand(pattern, folder => Folders.GetValueOrDefault(folder));
}
