using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>The reasons are fzf 0.76.0's own, printed by <c>become</c> with <c>--with-shell</c> (Linux 2026-12-21, Windows 2026-12-24).</summary>
[TestClass]
public sealed class FzfProgramSearchTests
{
    [TestMethod]
    [DataRow("bash", "/bin/bash", null)]
    [DataRow("/bin/bash", "/bin/bash", null)]
    [DataRow("./local", "./local", null)]
    [DataRow("local", null, "exec: \"local\": executable file not found in $PATH")]
    [DataRow("nosuch", null, "exec: \"nosuch\": executable file not found in $PATH")]
    [DataRow("passwd", null, "exec: \"passwd\": executable file not found in $PATH")]
    [DataRow("/no/such", null, "exec: \"/no/such\": stat /no/such: no such file or directory")]
    [DataRow("/etc/passwd", null, "exec: \"/etc/passwd\": permission denied")]
    [DataRow("/etc", null, "exec: \"/etc\": is a directory")]
    public void Find_OnUnix_SaysWhyAProgramCannotStart(string program, string? path, string? failure) =>
        Assert.AreEqual(new GoProgramLookup(path, failure), FzfProgramSearch.Find(program, OnUnix("/etc:/bin")));

    [TestMethod]
    public void Find_NameThatAnEmptyDirectoryOfPathGives_IsRefused() =>
        Assert.AreEqual("exec: \"local\": cannot run executable found relative to current directory", FzfProgramSearch.Find("local", OnUnix(":/bin")).Failure);

    [TestMethod]
    [DataRow(@"C:\here\cmd.exe", null, "exec: \"cmd\": cannot run executable found relative to current directory")]
    [DataRow(@"C:\other\cmd.exe", @"C:\Windows\System32\cmd.exe", null)]
    public void Find_OnWindows_RefusesAShellOfTheCurrentDirectory(string planted, string? path, string? failure)
    {
        ProgramFileSystem files = new(
            true, name => name == "PATH" ? @"C:\Windows\System32" : null, () => @"C:\here", @"C:\app", @"C:\Windows",
            file => file == planted || file == @"C:\Windows\System32\cmd.exe" ? ProgramFileKind.Executable : ProgramFileKind.Missing);

        Assert.AreEqual(new GoProgramLookup(path, failure), FzfProgramSearch.Find("cmd", files));
    }

    private static ProgramFileSystem OnUnix(string searchPath) => new(
        false, name => name == "PATH" ? searchPath : null, () => "/here", "/app", string.Empty, file => file switch
        {
            "/bin/bash" or "./local" => ProgramFileKind.Executable,
            "/etc/passwd" => ProgramFileKind.NotExecutable,
            "/etc" => ProgramFileKind.Directory,
            _ => ProgramFileKind.Missing,
        });
}
