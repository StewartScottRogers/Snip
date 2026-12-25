namespace Snip.Fd;

/// <summary>Which names fd 10.5.2 for Windows takes for programs, as measured.</summary>
[TestClass]
public sealed class WindowsFdEntryTypeReaderTests
{
    [TestMethod]
    [DataRow("run.exe", true)]
    [DataRow("c.com", true)]
    [DataRow("b.bat", true)]
    [DataRow("k.cmd", true)]
    [DataRow("a.b.exe", true)]
    [DataRow("noext", true)]
    [DataRow(".profile", true)]
    [DataRow(".exe", true)]
    [DataRow("RUN.EXE", false)]
    [DataRow("r.Exe", false)]
    [DataRow("a.exe.txt", false)]
    [DataRow("a.exe.", false)]
    [DataRow("a.exe ", false)]
    [DataRow("s.ps1", false)]
    [DataRow("j.js", false)]
    [DataRow("to.scr", false)]
    public void IsNamedLikeProgram_TakesFourLowerCaseExtensionsAndNone(string name, bool expected) =>
        Assert.AreEqual(expected, WindowsFdEntryTypeReader.IsNamedLikeProgram(name));
}
