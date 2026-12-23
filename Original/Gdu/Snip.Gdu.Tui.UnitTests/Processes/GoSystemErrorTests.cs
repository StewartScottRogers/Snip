namespace Snip.Gdu.Tui.Processes;

[TestClass]
public sealed class GoSystemErrorTests
{
    [TestMethod]
    [DataRow("No such file or directory", false, "no such file or directory")]
    [DataRow("Access is denied.", true, "Access is denied.")]
    public void InGosCase_EachSystem_IsGos(string text, bool isWindows, string expected) => Assert.AreEqual(expected, GoSystemError.InGosCase(text, isWindows));

    [TestMethod]
    public void Text_FileNotFound_IsTheSystemsReason() =>
        Assert.AreEqual(OperatingSystem.IsWindows() ? "The system cannot find the file specified." : "no such file or directory", GoSystemError.Text(2));
}
