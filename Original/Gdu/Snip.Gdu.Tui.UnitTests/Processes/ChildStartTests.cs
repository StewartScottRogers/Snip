using Snip.ProgramStart;

namespace Snip.Gdu.Tui.Processes;

[TestClass]
public sealed class ChildStartTests
{
    [TestMethod]
    public void For_OnWindows_GivesTheNameAsGivenAndEachArgumentAsGoWritesIt()
    {
        ChildProcessRequest request = new("explorer", @"D:\a dir\a&b")
        {
            Variables = new Dictionary<string, string> { ["A"] = "1" },
        };

        PreparedStart start = ChildStart.For(request, @"D:\Windows\explorer.exe", isWindows: true);

        Assert.IsNull(start.WithUnixSpawn);
        Assert.AreEqual(@"D:\Windows\explorer.exe", start.WithWindowsSpawn!.Path);
        Assert.AreEqual("explorer \"D:\\a dir\\a&b\"", start.WithWindowsSpawn.CommandLine);
        Assert.AreEqual("1", start.WithWindowsSpawn.AddedVariables["A"]);
    }

    [TestMethod]
    public void For_OffWindows_GivesTheNameAsGivenApartFromTheFile()
    {
        ChildProcessRequest request = new("xdg-open", "a b")
        {
            Variables = new Dictionary<string, string> { ["SNIP_A"] = "1" },
        };

        PreparedStart start = ChildStart.For(request, "/usr/bin/xdg-open", isWindows: false);

        Assert.IsNull(start.WithWindowsSpawn);
        Assert.AreEqual("/usr/bin/xdg-open", start.WithUnixSpawn!.Path);
        CollectionAssert.AreEqual(new[] { "xdg-open", "a b" }, start.WithUnixSpawn.Arguments.ToArray());
        CollectionAssert.Contains(start.WithUnixSpawn.Environment.ToArray(), "SNIP_A=1");
        Assert.IsTrue(start.WithUnixSpawn.BlocksNoSignal);
    }
}
