using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>Pins CPython 3.14.11's <c>ntpath.expanduser</c> (<c>Lib/ntpath.py</c> lines 345-389) and <c>expandvars</c> (lines 392-467), read from the source.</summary>
[TestClass]
public sealed class NtPathExpansionTests
{
    private static readonly Dictionary<string, string> Profile = new()
    {
        ["USERPROFILE"] = @"C:\Users\ann",
        ["USERNAME"] = "ann",
    };

    // Lines 356-363 and 370-389.
    [TestMethod]
    [DataRow("~", @"C:\Users\ann")]
    [DataRow(@"~\a.csv", @"C:\Users\ann\a.csv")]
    [DataRow("~/a.csv", @"C:\Users\ann/a.csv")]
    [DataRow("~ann/a.csv", @"C:\Users\ann/a.csv")]
    [DataRow(@"~bob\a.csv", @"C:\Users\bob\a.csv")]
    [DataRow("~bob", @"C:\Users\bob")]
    [DataRow("a~", "a~")]
    [DataRow("", "")]
    public void ExpandUser_KnownProfile_ReplacesALeadingTilde(string path, string expected)
    {
        Assert.AreEqual(expected, ExpansionOver(Profile).ExpandUser(path));
    }

    // Lines 382-383: a profile directory not named after the user gives no guess for another user.
    [TestMethod]
    public void ExpandUser_AnotherUserAndUnusualProfile_KeepsThePath()
    {
        NtPathExpansion expansion = ExpansionOver(new() { ["USERPROFILE"] = @"D:\home", ["USERNAME"] = "ann" });

        Assert.AreEqual(@"~bob\a", expansion.ExpandUser(@"~bob\a"));
        Assert.AreEqual(@"D:\home\a", expansion.ExpandUser(@"~ann\a"));
    }

    // Lines 364-368.
    [TestMethod]
    public void ExpandUser_NoUserProfile_UsesHomeDriveAndHomePath()
    {
        Assert.AreEqual(@"H:\me\a", ExpansionOver(new() { ["HOMEDRIVE"] = "H:", ["HOMEPATH"] = @"\me" }).ExpandUser(@"~\a"));
        Assert.AreEqual(@"\me\a", ExpansionOver(new() { ["HOMEPATH"] = @"\me" }).ExpandUser(@"~\a"));
        Assert.AreEqual(@"~\a", ExpansionOver([]).ExpandUser(@"~\a"));
    }

    [TestMethod]
    [DataRow("$dir/a", "data/a")]
    [DataRow("${dir}x", "datax")]
    [DataRow("%dir%x", "datax")]
    [DataRow("$a-b_1.csv", "dashed.csv")]
    [DataRow("${odd name}", "odd")]
    [DataRow("%odd name%", "odd")]
    [DataRow("%dir%%dir%", "datadata")]
    [DataRow("[$empty]", "[]")]
    public void ExpandVariables_SetVariable_IsReplaced(string path, string expected)
    {
        Assert.AreEqual(expected, ExpandVariables(path));
    }

    [TestMethod]
    [DataRow("$$", "$")]
    [DataRow("%%", "%")]
    [DataRow("$$dir", "$dir")]
    [DataRow("%%dir%%", "%dir%")]
    public void ExpandVariables_DoubledSign_BecomesOne(string path, string expected)
    {
        Assert.AreEqual(expected, ExpandVariables(path));
    }

    [TestMethod]
    [DataRow("'$dir %dir%'")]
    [DataRow("'$dir")]
    [DataRow("$unset")]
    [DataRow("${unset}")]
    [DataRow("%unset%")]
    [DataRow("${dir")]
    [DataRow("%dir")]
    [DataRow("^a$")]
    [DataRow("100%")]
    [DataRow("%a $dir")]
    [DataRow("${a $dir")]
    [DataRow("$é")]
    [DataRow("plain")]
    public void ExpandVariables_QuotedUnsetOrUnfinished_IsKept(string path)
    {
        Assert.AreEqual(path, ExpandVariables(path));
    }

    [TestMethod]
    public void ExpandVariables_AfterQuotedText_StillExpands()
    {
        Assert.AreEqual("'$dir'data", ExpandVariables("'$dir'$dir"));
    }

    // The process's own reader must answer an empty name rather than throw.
    [TestMethod]
    public void ExpandVariables_EmptyNameOverTheProcessEnvironment_IsKept()
    {
        Assert.AreEqual("${}", new NtPathExpansion(Environment.GetEnvironmentVariable).ExpandVariables("${}"));
    }

    private static string ExpandVariables(string path) => ExpansionOver(new()
    {
        ["dir"] = "data",
        ["a-b_1"] = "dashed",
        ["odd name"] = "odd",
        ["empty"] = string.Empty,
    }).ExpandVariables(path);

    private static NtPathExpansion ExpansionOver(Dictionary<string, string> environment) =>
        new(name => environment.GetValueOrDefault(name));
}
