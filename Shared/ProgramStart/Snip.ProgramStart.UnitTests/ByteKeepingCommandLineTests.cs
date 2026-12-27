namespace Snip.ProgramStart;

/// <summary>What is handed to <c>/bin/sh</c> for names that are not UTF-8; the fd and ripgrep differential tests run it on Linux (ADR-0469, ADR-0473).</summary>
[TestClass]
public sealed class ByteKeepingCommandLineTests
{
    // PathBytes holds the byte FF, which is not UTF-8, as this.
    private const string ByteFf = "\uDCFF";

    [TestMethod]
    public void ShellArgumentsFor_ArgumentNotUtf8_SpellsItsBytesInAsciiAndMarksTheOthers()
    {
        IReadOnlyList<string> arguments = ByteKeepingCommandLine.ShellArgumentsFor(["rm", "-é\\n", "é\\ %" + ByteFf + "\n"]);

        CollectionAssert.AreEqual(
            new[] { "-c", ByteKeepingCommandLine.Script.ReplaceLineEndings("\n"), "sh", "xrm", "x-é\\n", "b\\0303\\0251\\0134 %\\0377\n" },
            arguments.ToArray());
    }

    [TestMethod]
    public void IsNeededFor_OnlyACommandLineWithAByteThatIsNotUtf8()
    {
        Assert.IsTrue(ByteKeepingCommandLine.IsNeededFor(["cat", "bad" + ByteFf]));
        Assert.IsFalse(ByteKeepingCommandLine.IsNeededFor(["cat", "bad\uFFFD"]));
    }
}
