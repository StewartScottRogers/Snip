using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

[TestClass]
public sealed class FzfPreviewStartFailureTests
{
    [TestMethod]
    [DataRow(FzfPlatform.Unix, "/nonexist", "An error occurred trying to start process '/nonexist' with working directory '/x'. No such file or directory", "fork/exec /nonexist: no such file or directory")]
    [DataRow(FzfPlatform.Unix, "/x/noexec", "Permission denied", "fork/exec /x/noexec: permission denied")]
    [DataRow(FzfPlatform.Unix, "/no/such", "exec: \"/no/such\": stat /no/such: no such file or directory", "fork/exec /no/such: no such file or directory")]
    [DataRow(FzfPlatform.Unix, "/etc", "exec: \"/etc\": is a directory", "fork/exec /etc: permission denied")]
    [DataRow(FzfPlatform.Unix, "nonexistsh", "exec: \"nonexistsh\": executable file not found in $PATH", "exec: \"nonexistsh\": executable file not found in $PATH")]
    [DataRow(FzfPlatform.Windows, "cmd", "exec: \"cmd\": cannot run executable found relative to current directory", "exec: \"cmd\": cannot run executable found relative to current directory")]
    [DataRow(FzfPlatform.Windows, @"C:\gone.exe", @"fork/exec C:\gone.exe: The system cannot find the file specified.", @"fork/exec C:\gone.exe: The system cannot find the file specified.")]
    public void TextOf_Shell_IsWhatGoSays(FzfPlatform platform, string shell, string reason, string expected) =>
        Assert.AreEqual(expected, FzfPreviewStartFailure.TextOf(FzfShell.Choose(platform, shell, string.Empty), reason));
}
