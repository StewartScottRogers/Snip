using System.Diagnostics;

namespace Snip.Fd.Exec;

/// <summary>What is handed to <c>/bin/sh</c> for names that are not UTF-8; FdNameBytesExecDifferentialTests run it on Linux (ADR-0469).</summary>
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
    public void For_ArgumentNotUtf8_OnUnix_StartsTheShellWithItsBytesSpelled()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnUnix("/b", "/b/tool"));

        Assert.AreEqual("/bin/sh", start!.FileName);
        CollectionAssert.AreEqual(new[] { "xtool", "bbad\\0377" }, start.ArgumentList.Skip(3).ToArray());
        Assert.IsTrue(start.RedirectStandardOutput && start.RedirectStandardError && !start.RedirectStandardInput);
    }

    [TestMethod]
    public void For_ProgramNotUtf8_OnUnix_StartsTheShellWithItsPathSpelled()
    {
        string program = "/b/tool" + ByteFf;

        (ProcessStartInfo? start, _) = FdProcessStart.For([program], ProgramFiles.OnUnix(null, program));

        Assert.AreEqual("/bin/sh", start!.FileName);
        CollectionAssert.AreEqual(new[] { "b/b/tool\\0377" }, start.ArgumentList.Skip(3).ToArray());
    }

    [TestMethod]
    public void For_HalfASurrogatePair_OnWindows_StartsTheProgramItself()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.exe"));

        Assert.AreEqual("tool", start!.FileName);
        CollectionAssert.AreEqual(new[] { "bad" + ByteFf }, start.ArgumentList.ToArray());
    }

    [TestMethod]
    public void CostOf_ByteNotUtf8_CountsOneByte() =>
        Assert.AreEqual(1 + BatchCommandLineLimit.ArgumentOverhead, BatchCommandLineLimit.CostOf([ByteFf]));
}
