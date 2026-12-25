namespace Snip.Bat.Wildcards;

/// <summary>The paths, their order and their spelling, as bat 0.27.0 gave them on Windows (BL-956). They are joined with <c>|</c>.</summary>
[TestClass]
public sealed class WildcardSearchTests
{
    private static readonly string[] Files =
    [
        "a.txt", "B.txt", "b.rs", ".hidden.txt", "é.txt", @"one\c.txt", @"one\deep\d.txt", @"two\c.txt", @".dot\e.txt",
        @"C:\w\x.ini", @"server\share\s.txt", @"?\C:\w\x.ini",
    ];

    [TestMethod]
    [DataRow("*.txt", ".hidden.txt|B.txt|a.txt|é.txt")]
    [DataRow("./*.rs", "b.rs")]
    [DataRow(@".\.\*.rs", "b.rs")]
    [DataRow("nomatch*", "")]
    [DataRow("a**", "")]
    [DataRow("o[n/e]*", "", DisplayName = "a set may not hold a separator")]
    [DataRow("one/*", @"one\c.txt|one\deep")]
    [DataRow("one//*.txt", @"one\c.txt")]
    [DataRow("one*/", "one")]
    [DataRow("one*//", @"one\")]
    [DataRow("b.*/", "")]
    [DataRow("b.*/x", "")]
    [DataRow("*/c.txt", @"one\c.txt|two\c.txt")]
    [DataRow("a.txt/*", "")]
    [DataRow("missing/*", "")]
    [DataRow("a.txt/../b*", "")]
    [DataRow("one/**", @"one\deep")]
    [DataRow("one/**/*.txt", @"one\c.txt|one\deep\d.txt")]
    [DataRow("one/**/**/d.txt", @"one\deep\d.txt")]
    [DataRow("one/**/", @"one\deep")]
    [DataRow(".d*", ".dot")]
    [DataRow(".*", @".\..|.\.|.dot|.hidden.txt")]
    [DataRow(".*/b.rs", @".\..\b.rs|b.rs")]
    [DataRow("C:/w/*", @"C:/w\x.ini")]
    [DataRow(@"C:\w\*", @"C:\w\x.ini")]
    [DataRow("C:w/*", @"C:w\x.ini")]
    [DataRow("one/C:/w/*", @"C:w\x.ini", DisplayName = "a drive starts the path again")]
    [DataRow(@"\\server\share\*", @"\\server\share\s.txt")]
    [DataRow(@"\\server\sh?re", "")]
    [DataRow(@"\\?\C:\w\x.ini", @"\\?\C:\w\x.ini")]
    [DataRow(@"\\?\C:\", @"\\?\C:\")]
    public void Find_Pattern_GivesBatsPaths(string pattern, string expected)
    {
        string[] found = [.. WildcardSearch.Find(pattern, new FakeWildcardFiles(Files))];
        string[] wanted = expected.Length == 0 ? [] : expected.Split('|');

        CollectionAssert.AreEqual(wanted, found, string.Join('|', found));
    }

    [TestMethod]
    public void Find_DirectoryThatCannotBeListed_IsPassedOver()
    {
        FakeWildcardFiles files = new(Files);
        files.Locked.Add("one");

        CollectionAssert.AreEqual(new[] { @"two\c.txt" }, WildcardSearch.Find("[ot]*/*.txt", files).ToArray());
    }
}
