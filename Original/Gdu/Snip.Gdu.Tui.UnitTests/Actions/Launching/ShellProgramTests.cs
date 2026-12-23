namespace Snip.Gdu.Tui.Actions.Launching;

[TestClass]
public sealed class ShellProgramTests
{
    private const string Relative = "cannot run executable found relative to current directory";

    [TestMethod]
    [DataRow("fish", "/bin/sh", false, "fish")]
    [DataRow("", "/bin/sh", false, "/bin/sh")]
    [DataRow("", null, false, "/bin/bash")]
    [DataRow("fish -l", null, false, "fish -l")]
    [DataRow("", @"D:\sh.exe", true, @"D:\sh.exe")]
    [DataRow("", null, true, @"C:\WINDOWS\System32\cmd.exe")]
    [DataRow(@"\\server\tools\sh.exe", null, true, @"\\server\tools\sh.exe")]
    public void Choose_NameOrAbsolutePath_IsTheShell(string option, string? variable, bool isWindows, string expected) =>
        Assert.AreEqual(new ShellProgram(expected, null), Choose(option, variable, isWindows));

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Choose_VariableSetButEmpty_IsNoCommand(bool isWindows) =>
        Assert.AreEqual("exec: no command", Choose(string.Empty, string.Empty, isWindows).Refusal);

    [TestMethod]
    [DataRow("./sh", false)]
    [DataRow("tools/sh", false)]
    [DataRow("../sh", false)]
    [DataRow(@"tools\sh.exe", true)]
    [DataRow("tools/sh.exe", true)]
    [DataRow(@"\tools\sh.exe", true)]
    [DataRow("C:sh.exe", true)]
    public void Choose_PathThatDependsOnTheWorkingDirectory_IsRefused(string shell, bool isWindows)
    {
        string expected = $"exec: \"{shell}\": {Relative}";

        Assert.AreEqual(expected, Choose(shell, null, isWindows).Refusal);
        Assert.AreEqual(expected, Choose(string.Empty, shell, isWindows).Refusal);
    }

    private static ShellProgram Choose(string option, string? variable, bool isWindows) =>
        ShellProgram.Choose(option, name => name == (isWindows ? "COMSPEC" : "SHELL") ? variable : null, isWindows);
}
