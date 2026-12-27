using Snip.Bat.Pager;
using Snip.Command.Abstractions;
using Snip.SideEffects;
using Snip.TerminalDevices;

namespace Snip.Bat;

/// <summary>The pager. Each command line, output, warning and exit code was measured on 2026-12-22 with the pinned bat 0.27.0
/// (Windows x64) and stand-in programs on the PATH that recorded how they were started.</summary>
public sealed partial class BatCommandTests
{
    private const string PagedFixture = "<a\nb\n>";

    [TestMethod]
    [DataRow(null, null, null, "LESSCHARSET=UTF-8 /bin/less [-R] [-K]", DisplayName = "default")]
    [DataRow("less", null, null, "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow("less -F", null, null, "LESSCHARSET=UTF-8 /bin/less [-F]")]
    [DataRow(null, "less -F", null, "LESSCHARSET=UTF-8 /bin/less [-F]")]
    [DataRow(null, null, "less -F", "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow(null, null, "more -x", "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow(null, null, "most", "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow(null, null, "bat", "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow(null, null, "snip view", "LESSCHARSET=UTF-8 /bin/less [-R] [-K]")]
    [DataRow(null, null, "other -q 'x y'", "/bin/other [-q] [x y]")]
    [DataRow(null, "other", "less", "/bin/other")]
    [DataRow("more", "other", null, "/bin/more")]
    public void Run_PagingAlways_StartsThePagerBatStarts(string? option, string? batPager, string? pager, string expected)
    {
        BatTestSystem system = PagerSystem(batPager, pager);

        BatRunResult result = system.Run(["--paging=always", .. option is null ? Array.Empty<string>() : ["--pager", option], "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, PagedFixture, string.Empty), result);
        CollectionAssert.AreEqual(new[] { expected }, system.Pagers.Started);
        Assert.AreEqual(1, system.Pagers.Ended);
    }

    [TestMethod]
    public void Run_PagingAlwaysOnWindows_KeepsBackslashesAndFindsTheProgramOnThePath()
    {
        BatTestSystem system = new() { Windows = true };
        system.Variables["PATH"] = @"C:\a;C:\b";
        system.Pagers.Programs.Add(@"C:\b\less.exe");

        BatRunResult found = system.Run("--paging=always", "a.txt");
        BatRunResult named = system.Run("--paging=always", @"--pager='C:\my tools\less.exe' -X", "a.txt");

        Assert.AreEqual(new BatRunResult(0, PagedFixture, string.Empty), found);
        Assert.AreEqual(new BatRunResult(0, PagedFixture, string.Empty), named);
        CollectionAssert.AreEqual(new[] { @"LESSCHARSET=UTF-8 C:\b\less.exe [-R] [-K]", @"LESSCHARSET=UTF-8 C:\my tools\less.exe [-X]" }, system.Pagers.Started);
    }

    [TestMethod]
    [DataRow("-S")]
    [DataRow("--wrap=never")]
    public void Run_PagingAlwaysWithLongLinesChopped_TellsLessToChopThem(string option)
    {
        BatTestSystem system = new();

        _ = system.Run("--paging=always", option, "a.txt");

        CollectionAssert.AreEqual(new[] { "LESSCHARSET=UTF-8 /bin/less [-R] [-S] [-K]" }, system.Pagers.Started);
    }

    [TestMethod]
    public void Run_PagerGivenItsOwnArguments_IsNotAskedForItsVersion()
    {
        BatTestSystem system = new();

        _ = system.Run("--paging=always", "--pager=less -F", "a.txt");
        _ = system.Run("--paging=always", "--pager=other", "a.txt");

        Assert.IsEmpty(system.Pagers.AskedForVersion);
    }

    [TestMethod]
    [DataRow(false, "less 529 (x)\n", "[-R] [-F] [-K] [--no-init]")]
    [DataRow(false, "less 530 (x)\n", "[-R] [-F] [-K]")]
    [DataRow(true, "less 557 (x)\n", "[-R] [-F] [-K] [--no-init]")]
    [DataRow(true, "less 558 (x)\n", "[-R] [-F] [-K]")]
    [DataRow(false, "junk\n", "[-R] [-F] [-K] [--no-init]")]
    public void Run_Help_IsPagedWithTheArgumentsItsLessNeeds(bool windows, string version, string expected)
    {
        BatTestSystem system = new() { Windows = windows };
        system.Pagers.Version = new PagerVersionAnswer(0, version, string.Empty);

        BatRunResult result = system.Run("-h", windows ? @"--pager=C:\less.exe" : "--pager=less");

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(result.Output, "<A cat(1) clone with wings.\n");
        CollectionAssert.AreEqual(new[] { $"LESSCHARSET=UTF-8 {(windows ? @"C:\less.exe" : "/bin/less")} {expected}" }, system.Pagers.Started);
    }

    [TestMethod]
    public void Run_HelpWithBusyBoxLess_LeavesOutWhatItDoesNotKnow()
    {
        BatTestSystem system = new();
        system.Pagers.Version = new PagerVersionAnswer(1, string.Empty, "BusyBox v1.35.0 multi-call binary.\n");

        _ = system.Run("-h");

        CollectionAssert.AreEqual(new[] { "LESSCHARSET=UTF-8 /bin/less [-R] [-F]" }, system.Pagers.Started);
    }

    [TestMethod]
    [DataRow("--paging=never")]
    [DataRow("-P")]
    public void Run_HelpWithPagingOff_StartsNoPager(string option)
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run("-h", option);

        StringAssert.StartsWith(result.Output, "A cat(1) clone with wings.\n");
        Assert.IsEmpty(system.Pagers.Started);
    }

    [TestMethod]
    public void Run_HelpWhereProgramsAreRefused_IsPrintedWithoutAPagerAndIsNoRefusal()
    {
        BatTestSystem system = new();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        BatRunResult result = system.Run("-h");

        StringAssert.StartsWith(result.Output, "A cat(1) clone with wings.\n");
        Assert.IsEmpty(system.Pagers.Started);
        Assert.IsNull(scope.FirstRefusal);
    }

    [TestMethod]
    [DataRow("bat")]
    [DataRow("'x")]
    [DataRow("builtin")]
    public void Run_HelpWithAPagerBatCannotUse_PrintsNothingAndSucceeds(string pager)
    {
        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), new BatTestSystem().Run("-h", "--pager", pager));
    }

    [TestMethod]
    [DataRow("--paging=always -pp", false)]
    [DataRow("-p --paging=always -p", false)]
    [DataRow("--paging=always -P", false)]
    [DataRow("--paging=always --paging=never", false)]
    [DataRow("--paging=auto", false)]
    [DataRow("-pp --paging=always", true)]
    [DataRow("--paging=always -p", true)]
    [DataRow("-P --paging=always", true)]
    public void Run_PagingTurnedOffLater_PagesNothing(string arguments, bool paged)
    {
        BatRunResult result = new BatTestSystem().Run([.. arguments.Split(' '), "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, paged ? PagedFixture : "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("", null)]
    [DataRow(null, "")]
    public void Run_EmptyPager_PagesNothing(string? batPager, string? pager)
    {
        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), PagerSystem(batPager, pager).Run("--paging=always", "a.txt"));
    }

    [TestMethod]
    [DataRow("bat", "Use of bat as a pager is disallowed in order to avoid infinite recursion problems")]
    [DataRow("/usr/bin/bat.x -p", "Use of bat as a pager is disallowed in order to avoid infinite recursion problems")]
    [DataRow("snip view", "Use of bat as a pager is disallowed in order to avoid infinite recursion problems")]
    [DataRow("'other", "Could not parse pager command.")]
    public void Run_PagerRefused_ReportsItAndExitsOne(string pager, string message)
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", "--pager", pager, "a.txt");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + message + "\n"), result);
    }

    [TestMethod]
    [DataRow("nosuch -x", "nosuch", false)]
    [DataRow("'' x", "", false)]
    [DataRow("less", "less", true)]
    [DataRow("./less", "./less", true)]
    public void Run_PagerNotFoundOrNotStarted_WarnsAndPrintsToStandardOutput(string pager, string named, bool failsToStart)
    {
        BatTestSystem system = new() { Pagers = new FakePagerProcesses { FailsToStart = failsToStart } };

        BatRunResult result = system.Run("--paging=always", "--pager", pager, "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", $"{BatRunResult.WarningPrefix}Pager '{named}' not found, outputting to stdout instead\n"), result);
    }

    [TestMethod]
    public void Run_PagingAlwaysWithNoFileThatExists_StartsNoPager()
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run("--paging=always", "missing.txt");

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Output);
        Assert.IsEmpty(system.Pagers.Started);
    }

    [TestMethod]
    public void Run_PagingAlwaysWithOneFileMissing_PagesTheOtherAndReportsTheMissingOne()
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", "missing.txt", "a.txt");

        Assert.AreEqual(new BatRunResult(1, PagedFixture, BatRunResult.ErrorPrefix + "'missing.txt': No such file or directory (os error 2)\n"), result);
    }

    [TestMethod]
    public void Run_PagingAlwaysWithStandardInput_PagesIt()
    {
        Assert.AreEqual(new BatRunResult(0, "<q>", string.Empty), new BatTestSystem { StandardInput = "q" }.Run("--paging=always"));
    }

    [TestMethod]
    public void Run_PagerQuitsEarly_EndsWithoutAnError()
    {
        BatTestSystem system = new() { Pagers = new FakePagerProcesses { QuitsAtOnce = true } };

        BatRunResult result = system.Run("--paging=always", "a.txt", "missing.txt");

        Assert.AreEqual(new BatRunResult(0, "<>", string.Empty), result);
        Assert.AreEqual(1, system.Pagers.Ended);
    }

    [TestMethod]
    public void Run_PagingAlwaysWithAList_PagesTheList()
    {
        BatRunResult languages = new BatTestSystem().Run("--paging=always", "-L", "-r", "1:2");
        BatRunResult themes = new BatTestSystem().Run("--paging=always", "--list-themes");

        Assert.AreEqual(new BatRunResult(0, "<ActionScript:as\nAda:adb,ads,gpr\n>", string.Empty), languages);
        StringAssert.StartsWith(themes.Output, "<1337\n");
    }

    [TestMethod]
    public void Run_BuiltinPagerWithoutATerminal_PrintsNothingAndStopsAtTheFirstError()
    {
        BatRunResult printed = new BatTestSystem().Run("--paging=always", "--pager=builtin", "a.txt");
        BatRunResult failed = new BatTestSystem().Run("--paging=always", "--pager=builtin", "a.txt", "missing1", "missing2");

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), printed);
        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "'missing1': No such file or directory (os error 2)\n"), failed);
    }

    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("a.txt missing.txt")]
    public void Run_BuiltinPagerAtATerminal_ShowsTheFileThereAndExitsZeroOnQuit(string files)
    {
        Pager.Builtin.FakePagerTerminal terminal = new Pager.Builtin.FakePagerTerminal { Size = new TerminalDeviceSize(80, 24) }.Type("File:", "q");

        BatRunResult result = RunAtATerminal(terminal, ["--paging=always", "--pager=builtin", .. files.Split(' ')]);

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), result);
        Assert.AreEqual(1, terminal.Opened);
        Assert.Contains("restore", terminal.Events);
    }

    [TestMethod]
    public void Run_HelpWithTheBuiltinPagerAtATerminal_PagesTheHelp()
    {
        Pager.Builtin.FakePagerTerminal terminal = new Pager.Builtin.FakePagerTerminal { Size = new TerminalDeviceSize(80, 24) }.Type("wings", "q");

        BatRunResult result = RunAtATerminal(terminal, "-h", "--pager=builtin");

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), result);
        Assert.AreEqual(1, terminal.Opened);
    }

    [TestMethod]
    public void Run_BuiltinPagerWithNoTerminalToOpen_PrintsNothing()
    {
        Pager.Builtin.FakePagerTerminal terminal = new() { OpenFailure = new IOException() };

        BatRunResult result = RunAtATerminal(terminal, "--paging=always", "--pager=builtin", "a.txt");

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), result);
    }

    [TestMethod]
    public void Run_BuiltinPagerWhereTheTerminalIsRefused_IsRefusedAndOpensNothing()
    {
        Pager.Builtin.FakePagerTerminal terminal = new();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        _ = Assert.ThrowsExactly<SideEffectRefusedException>(() => RunAtATerminal(terminal, "--paging=always", "--pager=builtin", "a.txt"));

        Assert.AreEqual(0, terminal.Opened);
        Assert.IsEmpty(terminal.Written);
        Assert.IsNotNull(scope.FirstRefusal);
    }

    private static BatRunResult RunAtATerminal(Pager.Builtin.FakePagerTerminal terminal, params string[] arguments)
    {
        BatTestSystem system = new() { Pagers = new FakePagerProcesses { OutputIsTerminal = true } };
        using StringWriter output = new();
        using StringWriter error = new();
        using StringReader input = new(string.Empty);
        int exitCode = new BatCommand(system.ToSystem() with { Terminal = terminal }).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return new BatRunResult(exitCode, output.ToString(), error.ToString());
    }

    private static BatTestSystem PagerSystem(string? batPager, string? pager)
    {
        BatTestSystem system = new();
        foreach ((string name, string? value) in new[] { ("BAT_PAGER", batPager), ("PAGER", pager) })
        {
            if (value is not null)
            {
                system.Variables[name] = value;
            }
        }

        return system;
    }
}
