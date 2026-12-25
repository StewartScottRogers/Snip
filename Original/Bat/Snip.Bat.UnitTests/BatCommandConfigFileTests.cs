using Snip.Bat.Pager;
using Snip.SideEffects;
using Snip.UserSettings;

namespace Snip.Bat;

/// <summary>The config file for every user, as <c>snip view</c> takes options and a pager from it.</summary>
[TestClass]
public sealed class BatCommandConfigFileTests
{
    [TestMethod]
    [DataRow(false, "/etc/bat/config")]
    [DataRow(true, @"C:\ProgramData\bat\config")]
    public void Run_SystemConfigFile_AppliesUnderTheUsers(bool windows, string systemFile)
    {
        BatTestSystem system = new() { Windows = windows };
        system.Variables["BAT_CONFIG_PATH"] = "user.conf";
        system.TextFiles[systemFile] = "--decorations=always --color=never\n--style=numbers\n";

        BatRunResult systemOnly = system.Run("q.txt");
        system.TextFiles["user.conf"] = "--style=plain\n";
        BatRunResult both = system.Run("q.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 q\n", string.Empty), systemOnly);
        Assert.AreEqual(0, both.ExitCode);
        Assert.AreEqual("q", both.Output.TrimEnd('\n'));
    }

    [TestMethod]
    public void Run_UsersConfigFileIsALinkToTheSystems_IsReadOnce()
    {
        BatTestSystem system = new();
        system.Variables["BAT_CONFIG_PATH"] = "user.conf";
        system.TextFiles["/etc/bat/config"] = "--list-themes";
        system.TextFiles["user.conf"] = "--list-themes";
        system.Links["user.conf"] = "/etc/bat/config";

        Assert.AreEqual(0, system.Run().ExitCode);
    }

    [TestMethod]
    public void Run_PagerInTheSystemConfigFile_IsStartedAsFromTheUsers()
    {
        BatTestSystem system = new();
        system.TextFiles["/etc/bat/config"] = "--paging=always --pager=other";

        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(new BatRunResult(0, "<a\nb\n>", string.Empty), result);
        CollectionAssert.AreEqual(new[] { "/bin/other" }, system.Pagers.Started);
    }

    [TestMethod]
    public void Run_PagerInTheSystemConfigFileOfAPipedRun_IsNotStarted()
    {
        BatTestSystem system = new();
        system.TextFiles["/etc/bat/config"] = "--pager=other";

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), system.Run("a.txt"));
        Assert.IsEmpty(system.Pagers.Started);
    }

    // Measured with bat 0.27.0: only -n or -b typed on the command line numbers the lines written to a pipe.
    [TestMethod]
    [DataRow("-n", "s.txt", "a\n\n\n\nb\tc\n")]
    [DataRow("-b", "s.txt", "a\n\n\n\nb\tc\n")]
    [DataRow("-n", "--style=numbers s.txt", "a\n\n\n\nb\tc\n")]
    [DataRow("-n", "-n s.txt", "   1 a\n   2 \n   3 \n   4 \n   5 b   c\n")]
    [DataRow("-b", "-b s.txt", "   1 a\n     \n     \n     \n   2 b   c\n")]
    [DataRow("", "-n s.txt", "   1 a\n   2 \n   3 \n   4 \n   5 b   c\n")]
    [DataRow("", "-b s.txt", "   1 a\n     \n     \n     \n   2 b   c\n")]
    [DataRow("-n", "--decorations=always s.txt", "   1 a\n   2 \n   3 \n   4 \n   5 b   c\n")]
    public void Run_NumberOptionWithPipedOutput_NumbersLinesOnlyWhenTheCommandLineAsks(string configured, string arguments, string expected)
    {
        BatTestSystem configFile = new();
        configFile.Variables["BAT_CONFIG_PATH"] = "user.conf";
        configFile.TextFiles["user.conf"] = configured;
        BatTestSystem variable = new();
        variable.Variables["BAT_OPTS"] = configured;

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), configFile.Run(arguments.Split(' ')));
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), variable.Run(arguments.Split(' ')));
    }

    [TestMethod]
    [DataRow("-n")]
    [DataRow("-b")]
    public void Run_NumberOptionInTheConfigFileWithPipedOutput_KeepsLineEndingsAndStandardInput(string configured)
    {
        BatTestSystem system = new() { StandardInput = "q\r\n\nz" };
        system.Variables["BAT_CONFIG_PATH"] = "user.conf";
        system.TextFiles["user.conf"] = configured;
        system.Files["crlf.txt"] = "a\r\n\r\nb"u8.ToArray();

        Assert.AreEqual(new BatRunResult(0, "a\r\n\r\nbq\r\n\nz", string.Empty), system.Run("crlf.txt", "-"));
    }

    // The real process starter, given a program that exists: only the gate keeps it from running.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_PagerInAConfigFileWhereProgramsAreRefused_StartsNothing(bool everyUsers)
    {
        string program = Environment.ProcessPath!;
        BatTestSystem fakes = new();
        BatSystem system = fakes.ToSystem() with { Pagers = new SystemPagerProcesses(), Windows = OperatingSystem.IsWindows() };
        fakes.TextFiles[everyUsers ? system.SystemConfigFile : system.ConfigFile] = $"--paging=always --pager=\"'{program}'\"";
        using StringWriter output = new();
        using StringWriter error = new();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new BatCommand(system).Run(new(["a.txt"], TextReader.Null, output, error, CancellationToken.None)));

        StringAssert.Contains(scope.FirstRefusal, program);
        Assert.AreEqual(string.Empty, output.ToString());
        Assert.AreEqual(string.Empty, error.ToString());
    }

    // ADR-0440: a hostile file or an own one, the run is that of no file.
    [TestMethod]
    [DataRow("--paging=always --pager=other")]
    [DataRow("--bogus")]
    [DataRow("--decorations=always --style=numbers")]
    [DataRow("'")]
    public void Run_ConfigFilesWhileUserSettingsAreIgnored_AreNotRead(string configured)
    {
        BatTestSystem system = new();
        system.Variables["BAT_CONFIG_PATH"] = "user.conf";
        system.TextFiles["/etc/bat/config"] = configured;
        system.TextFiles["user.conf"] = configured;

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
        Assert.IsEmpty(system.Pagers.Started);
    }
}
