namespace Snip.Mcp;

/// <summary>The switch looks for one file, where Standards/Compatibility.md names it.</summary>
[TestClass]
public sealed class ToolsOffSwitchTests
{
    [TestMethod]
    public void FilePath_LocalApplicationDataIsSet_IsUnderIt()
    {
        ToolsOffSwitch offSwitch = new(name => name == "LOCALAPPDATA" ? "local" : null, "home", _ => false);

        string path = offSwitch.FilePath;

        Assert.AreEqual(Path.Combine("local", "darkfactory", "tools-off"), path);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void FilePath_NoLocalApplicationData_IsUnderTheHomeFolder(string? local)
    {
        ToolsOffSwitch offSwitch = new(_ => local, "home", _ => false);

        string path = offSwitch.FilePath;

        Assert.AreEqual(Path.Combine("home", ".local", "share", "darkfactory", "tools-off"), path);
    }

    [TestMethod]
    public void IsOff_FileAppearsAndGoes_FollowsIt()
    {
        string? asked = null;
        bool there = false;
        ToolsOffSwitch offSwitch = new(_ => "local", "home", path => { asked = path; return there; });
        Assert.IsFalse(offSwitch.IsOff);

        there = true;

        Assert.IsTrue(offSwitch.IsOff);
        Assert.AreEqual(offSwitch.FilePath, asked);
    }
}
