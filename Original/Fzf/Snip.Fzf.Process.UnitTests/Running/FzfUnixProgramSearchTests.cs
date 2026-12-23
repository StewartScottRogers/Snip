namespace Snip.Fzf.Process.Running;

/// <summary>The reasons are fzf 0.76.0's own, printed by <c>become</c> with <c>--with-shell</c> (WSL, 2026-12-21).</summary>
[TestClass]
public sealed class FzfUnixProgramSearchTests
{
    [TestMethod]
    [DataRow("nosuch", "exec: \"nosuch\": executable file not found in $PATH")]
    [DataRow("passwd", "exec: \"passwd\": executable file not found in $PATH")]
    [DataRow("/no/such", "exec: \"/no/such\": stat /no/such: no such file or directory")]
    [DataRow("/etc/passwd", "exec: \"/etc/passwd\": permission denied")]
    [DataRow("/etc", "exec: \"/etc\": is a directory")]
    [DataRow("/bin/bash", null)]
    [DataRow("bash", null)]
    [DataRow("local", null)]
    public void FailureOf_SaysWhyAProgramCannotStart(string program, string? expected) =>
        Assert.AreEqual(expected, FzfUnixProgramSearch.FailureOf(program, "/etc::/bin", Look));

    [TestMethod]
    [DataRow("bash", "/bin/bash")]
    [DataRow("local", "./local")]
    [DataRow("passwd", null)]
    [DataRow("nosuch", null)]
    [DataRow("/etc/passwd", "/etc/passwd")]
    public void PathOf_IsTheFirstExecutableInTheSearchPathOrThePathGiven(string program, string? expected) =>
        Assert.AreEqual(expected, FzfUnixProgramSearch.PathOf(program, "/etc::/bin", Look));

    private static FzfProgramFile Look(string path) => path switch
    {
        "/bin/bash" or "./local" => FzfProgramFile.Executable,
        "/etc/passwd" => FzfProgramFile.NotExecutable,
        "/etc" => FzfProgramFile.Directory,
        _ => FzfProgramFile.Missing,
    };
}
