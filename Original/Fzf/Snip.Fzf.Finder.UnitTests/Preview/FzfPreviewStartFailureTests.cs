using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

[TestClass]
public sealed class FzfPreviewStartFailureTests
{
    [TestMethod]
    [DataRow(FzfPlatform.Unix, "/nonexist", "An error occurred trying to start process '/nonexist' with working directory '/x'. No such file or directory", "fork/exec /nonexist: no such file or directory")]
    [DataRow(FzfPlatform.Unix, "/x/noexec", "Permission denied", "fork/exec /x/noexec: permission denied")]
    [DataRow(FzfPlatform.Unix, "nonexistsh", "No such file or directory", "exec: \"nonexistsh\": executable file not found in $PATH")]
    [DataRow(FzfPlatform.Windows, "nonexistsh", "The system cannot find the file specified.", "exec: \"nonexistsh\": executable file not found in %PATH%")]
    public void TextOf_Shell_IsWhatGoSays(FzfPlatform platform, string shell, string reason, string expected) =>
        Assert.AreEqual(expected, FzfPreviewStartFailure.TextOf(FzfShell.Choose(platform, shell, string.Empty), reason));
}
