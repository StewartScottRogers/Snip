namespace Snip.Fzf.Process.Running;

/// <summary>
/// The shell and command line fzf 0.76.0 starts, measured on 2026-12-18 with the pinned Linux binary in WSL
/// (a logging shell recorded its arguments) and the pinned Windows binary (a logging program recorded its
/// command line), and translated from <c>NewExecutor</c> and <c>ExecCommand</c>.
/// </summary>
[TestClass]
public sealed class FzfShellTests
{
    [TestMethod]
    public void Choose_LinuxWithShellVariable_RunsCommandWithDashC()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/bash", string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("ps -o args= -p $$; true", ownProcessGroup: false);

        Assert.AreEqual(FzfShellKind.Posix, shell.Kind);
        Assert.AreEqual("/bin/bash", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "-c", "ps -o args= -p $$; true" }, commandLine.Arguments.ToArray());
        Assert.IsNull(commandLine.RawArguments);
        Assert.IsFalse(commandLine.NewProcessGroup);
    }

    [TestMethod]
    public void Choose_MacOSWithZsh_RunsCommandWithDashCInItsOwnProcessGroup()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/zsh", string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("cat {}", ownProcessGroup: true);

        Assert.AreEqual("/bin/zsh", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "-c", "cat {}" }, commandLine.Arguments.ToArray());
        Assert.IsTrue(commandLine.NewProcessGroup);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void Choose_UnixWithoutShellVariable_UsesSh(string? shellVariable)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, shellVariable, string.Empty);

        Assert.AreEqual("sh", shell.Program);
        CollectionAssert.AreEqual(new[] { "-c" }, shell.Arguments.ToArray());
    }

    [TestMethod]
    public void Choose_UnixWithShellQuotedWords_SplitsThemAsShellWords()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/bash", "/tmp/m357/myshell 'x y' \"z\\\" w\" -c\n");

        FzfCommandLine commandLine = shell.CommandLineFor("true", ownProcessGroup: false);

        Assert.AreEqual("/tmp/m357/myshell", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "x y", "z\" w", "-c", "true" }, commandLine.Arguments.ToArray());
    }

    [TestMethod]
    public void Choose_UnixWithShellOneWord_PassesCommandAsOnlyArgument()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/bash", "myshell");

        FzfCommandLine commandLine = shell.CommandLineFor("true", ownProcessGroup: false);

        Assert.AreEqual("myshell", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "true" }, commandLine.Arguments.ToArray());
    }

    [TestMethod]
    public void Choose_UnixWithShellSemicolon_StopsAtIt()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/sh", "/tmp/m357/myshell a;b -c");

        Assert.AreEqual("/tmp/m357/myshell", shell.Program);
        CollectionAssert.AreEqual(new[] { "a" }, shell.Arguments.ToArray());
    }

    [TestMethod]
    [DataRow("   ")]
    [DataRow("/tmp/m357/myshell 'unterminated")]
    public void Choose_UnixWithShellBlankOrInvalid_FallsBackToShellVariable(string withShell)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/tmp/m357/myshell", withShell);

        Assert.AreEqual("/tmp/m357/myshell", shell.Program);
        CollectionAssert.AreEqual(new[] { "-c" }, shell.Arguments.ToArray());
    }

    [TestMethod]
    [DataRow("/usr/bin/fish", FzfShellKind.Fish)]
    [DataRow("fish", FzfShellKind.Fish)]
    [DataRow("/tmp/m357/nu", FzfShellKind.Nushell)]
    [DataRow("/usr/bin/fish4", FzfShellKind.Posix)]
    [DataRow("/usr/bin/nu.exe", FzfShellKind.Posix)]
    [DataRow("/usr/bin/cmd", FzfShellKind.Posix)]
    public void Choose_UnixShellName_DecidesKind(string shellVariable, FzfShellKind expected)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, shellVariable, string.Empty);

        Assert.AreEqual(expected, shell.Kind);
    }

    [TestMethod]
    public void Choose_WindowsWithoutShellVariable_RunsCmdWithSlashSSlashC()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, null, string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("echo %CMDCMDLINE%> \"w1.txt\"", ownProcessGroup: true);

        Assert.AreEqual(FzfShellKind.Cmd, shell.Kind);
        Assert.AreEqual("cmd", commandLine.Program);
        Assert.IsEmpty(commandLine.Arguments);
        Assert.AreEqual("/s/c \"echo %CMDCMDLINE%> \"w1.txt\"\"", commandLine.RawArguments);
        Assert.IsFalse(commandLine.NewProcessGroup);
    }

    [TestMethod]
    public void Choose_WindowsWithShellCmd_UsesItsWordsBeforeQuotedCommand()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "powershell", "cmd /d /c");

        FzfCommandLine commandLine = shell.CommandLineFor("echo hi", ownProcessGroup: false);

        Assert.AreEqual("cmd", commandLine.Program);
        Assert.AreEqual("/d /c \"echo hi\"", commandLine.RawArguments);
    }

    [TestMethod]
    public void Choose_WindowsWithShellCmdAlone_LeavesSpaceBeforeQuotedCommand()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, null, "cmd.exe");

        Assert.AreEqual(" \"dir\"", shell.CommandLineFor("dir", ownProcessGroup: false).RawArguments);
    }

    [TestMethod]
    [DataRow("powershell", FzfShellKind.WindowsPowerShell)]
    [DataRow("powershell.exe", FzfShellKind.WindowsPowerShell)]
    [DataRow("pwsh", FzfShellKind.Pwsh)]
    [DataRow(@"C:\Program Files\PowerShell\7\pwsh.exe", FzfShellKind.Pwsh)]
    public void Choose_WindowsPowerShell_RunsCommandWithNoProfileCommand(string shellVariable, FzfShellKind expected)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, shellVariable, string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("Set-Content -Path p1.txt -Value 1", ownProcessGroup: false);

        Assert.AreEqual(expected, shell.Kind);
        Assert.AreEqual(shellVariable, commandLine.Program);
        CollectionAssert.AreEqual(new[] { "-NoProfile", "-Command", "Set-Content -Path p1.txt -Value 1" }, commandLine.Arguments.ToArray());
        Assert.IsNull(commandLine.RawArguments);
        Assert.IsFalse(commandLine.NewProcessGroup);
    }

    [TestMethod]
    public void CommandLineFor_PwshInOwnProcessGroup_AddsNonInteractiveFirst()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "pwsh", string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("Get-Content x", ownProcessGroup: true);

        CollectionAssert.AreEqual(new[] { "-NonInteractive", "-NoProfile", "-Command", "Get-Content x" }, commandLine.Arguments.ToArray());
        Assert.IsTrue(commandLine.NewProcessGroup);
    }

    [TestMethod]
    public void CommandLineFor_WindowsPowerShellInOwnProcessGroup_StaysInFzfsGroup()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "powershell", string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("Get-Content x", ownProcessGroup: true);

        CollectionAssert.AreEqual(new[] { "-NoProfile", "-Command", "Get-Content x" }, commandLine.Arguments.ToArray());
        Assert.IsFalse(commandLine.NewProcessGroup);
    }

    [TestMethod]
    [DataRow("PWSH")]
    [DataRow("other")]
    [DataRow("PowerShell.exe")]
    [DataRow("Cmd")]
    public void Choose_WindowsUnrecognisedName_RunsCommandWithDashCInOwnGroup(string shellVariable)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, shellVariable, string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("echo", ownProcessGroup: true);

        Assert.AreEqual(FzfShellKind.Posix, shell.Kind);
        CollectionAssert.AreEqual(new[] { "-c", "echo" }, commandLine.Arguments.ToArray());
        Assert.IsTrue(commandLine.NewProcessGroup);
    }

    [TestMethod]
    [DataRow("NU.exe")]
    [DataRow("nu")]
    [DataRow(@"C:\tools\Nu.EXE")]
    public void Choose_WindowsNushell_RunsCommandWithDashCInOwnGroup(string shellVariable)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, shellVariable, string.Empty);

        FzfCommandLine commandLine = shell.CommandLineFor("echo", ownProcessGroup: true);

        Assert.AreEqual(FzfShellKind.Nushell, shell.Kind);
        CollectionAssert.AreEqual(new[] { "-c", "echo" }, commandLine.Arguments.ToArray());
        Assert.IsTrue(commandLine.NewProcessGroup);
    }

    [TestMethod]
    public void Choose_WindowsWithShellQuotes_SplitsOnWhitespaceOnly()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "cmdlog", "pwshlog   'a b'  -x");

        FzfCommandLine commandLine = shell.CommandLineFor("echo 'a''b'", ownProcessGroup: false);

        Assert.AreEqual(FzfShellKind.Pwsh, shell.Kind);
        Assert.AreEqual("pwshlog", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "'a", "b'", "-x", "echo 'a''b'" }, commandLine.Arguments.ToArray());
    }

    [TestMethod]
    public void Choose_WindowsWithShellBlank_FallsBackToShellVariable()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "other", "   ");

        Assert.AreEqual("other", shell.Program);
        CollectionAssert.AreEqual(new[] { "-c" }, shell.Arguments.ToArray());
    }

    [TestMethod]
    [DataRow(@"C:\Windows\System32\cmd.exe", FzfShellKind.Cmd)]
    [DataRow("C:cmd.exe", FzfShellKind.Cmd)]
    [DataRow("D:/tools/pwsh/", FzfShellKind.Pwsh)]
    [DataRow(@"C:\cmd\", FzfShellKind.Cmd)]
    [DataRow(@"C:\", FzfShellKind.Posix)]
    [DataRow("/", FzfShellKind.Posix)]
    [DataRow("1:cmd", FzfShellKind.Posix)]
    public void Choose_WindowsPath_DecidesKindFromItsLastElement(string shellVariable, FzfShellKind expected)
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, shellVariable, string.Empty);

        Assert.AreEqual(expected, shell.Kind);
    }

    [TestMethod]
    public void Quote_Shell_QuotesForItsKind()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "/usr/bin/fish", string.Empty);

        Assert.AreEqual(@"'a\'b\\c'", shell.Quote(@"a'b\c"));
    }

    [TestMethod]
    public async Task WithWindowsProgramPathAsync_WindowsShellWithSlash_RunsCygpath()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "C:\\msys64\\usr\\bin\\bash\n"));
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "/usr/bin/bash", string.Empty);

        FzfShell resolved = await shell.WithWindowsProgramPathAsync(runner, CancellationToken.None);

        Assert.AreEqual(@"C:\msys64\usr\bin\bash", resolved.Program);
        Assert.AreEqual(FzfShellKind.Posix, resolved.Kind);
        FzfProcessRequest request = runner.Requests.Single();
        Assert.AreEqual("cygpath", request.CommandLine.Program);
        CollectionAssert.AreEqual(new[] { "-w", "/usr/bin/bash" }, request.CommandLine.Arguments.ToArray());
        Assert.AreEqual(FzfOutputMode.Capture, request.StandardOutput);
    }

    [TestMethod]
    public async Task WithWindowsProgramPathAsync_CygpathFails_KeepsProgram()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.NotStarted("not found"));
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, "/usr/bin/bash", string.Empty);

        FzfShell resolved = await shell.WithWindowsProgramPathAsync(runner, CancellationToken.None);

        Assert.AreSame(shell, resolved);
    }

    [TestMethod]
    [DataRow(FzfPlatform.Windows, @"C:\Program Files\Git\bin\bash.exe")]
    [DataRow(FzfPlatform.Unix, "/bin/bash")]
    public async Task WithWindowsProgramPathAsync_NothingToConvert_RunsNothing(FzfPlatform platform, string shellVariable)
    {
        ScriptedProcessRunner runner = new();
        FzfShell shell = FzfShell.Choose(platform, shellVariable, string.Empty);

        FzfShell resolved = await shell.WithWindowsProgramPathAsync(runner, CancellationToken.None);

        Assert.AreSame(shell, resolved);
        Assert.IsEmpty(runner.Requests);
    }

    [TestMethod]
    public void Choose_NullWithShell_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfShell.Choose(FzfPlatform.Unix, null, null!));
    }

    [TestMethod]
    public void CommandLineFor_NullCommand_Throws()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, null, string.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => shell.CommandLineFor(null!, ownProcessGroup: false));
    }

    [TestMethod]
    public async Task WithWindowsProgramPathAsync_NullRunner_Throws()
    {
        FzfShell shell = FzfShell.Choose(FzfPlatform.Windows, null, string.Empty);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => shell.WithWindowsProgramPathAsync(null!, CancellationToken.None));
    }
}
