namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdExecErrorMessagesTests
{
    [TestMethod]
    [DataRow("nosuchprog", "\"nosuchprog\"")]
    [DataRow("no\\such\"prog", "\"no\\\\such\\\"prog\"")]
    [DataRow("a\tb\rc\nd", "\"a\\tb\\rc\\nd\"")]
    [DataRow("\u001b", "\"\\u{1b}\"")]
    public void RustDebugQuoted_Text_EscapesAsRustDoes(string text, string expected)
    {
        string quoted = FdExecErrorMessages.RustDebugQuoted(text);

        Assert.AreEqual(expected, quoted);
    }

    [TestMethod]
    public void CommandNotFound_Program_GivesFdsLine()
    {
        string line = FdExecErrorMessages.CommandNotFound("nosuchprog");

        Assert.AreEqual("[fd error]: Command not found: \"nosuchprog\"", line);
    }

    [TestMethod]
    public void ProblemWhileExecuting_Message_GivesFdsLine()
    {
        string line = FdExecErrorMessages.ProblemWhileExecuting("bad image");

        Assert.AreEqual("[fd error]: Problem while executing command: bad image", line);
    }
}
