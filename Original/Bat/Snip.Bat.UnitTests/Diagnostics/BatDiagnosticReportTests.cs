using Snip.Bat.ColourSchemes;
using Snip.Bat.Pager;
using Snip.Bat.UserFiles;
using Snip.SideEffects;

namespace Snip.Bat.Diagnostics;

/// <summary><c>snip view --diagnostic</c>: the layout and wording the pinned bat 0.27.0 printed, measured 2026-12-22, with
/// made-up values and the differences ADR-0239 decides.</summary>
[TestClass]
public sealed class BatDiagnosticReportTests
{
    [TestMethod]
    public void Run_Diagnostic_PrintsEverySectionAsBatDoes()
    {
        BatTestSystem system = new();
        system.Variables["PATH"] = "/bin";
        system.Variables["BAT_THEME"] = "Nord";
        system.Variables["LESS"] = "-R -F";
        system.Variables["NO_COLOR"] = string.Empty;
        system.UserFiles.Files[Path.Combine("/config/bat", "config")] = "# mine\n--tabs=2\n\n  \n"u8.ToArray();
        system.UserFiles.Directories["/cache/bat"] = [new("sub", null, true), new("b.txt", 5, false), new("link", null, false), new("B.txt2", 1, false)];

        BatRunResult result = system.Run("--diagnostic", "a b.txt", "--tabs=3");

        string expected = $"""
            #### Software version

            bat 0.27.0 (a1a7917)

            #### Operating system

            - OS: Example OS 1
            - Kernel: 1.2.3

            #### Command-line

            ```bash
            snip view --diagnostic 'a b.txt' --tabs=3
            ```

            #### Environment variables

            ```bash
            BAT_CACHE_PATH=<not set>
            BAT_CONFIG_DIR=<not set>
            BAT_CONFIG_PATH=<not set>
            BAT_OPTS=<not set>
            BAT_PAGER=<not set>
            BAT_PAGING=<not set>
            BAT_STYLE=<not set>
            BAT_TABS=<not set>
            BAT_THEME=Nord
            BAT_WIDTH=<not set>
            BAT_THEME_DARK=<not set>
            BAT_THEME_LIGHT=<not set>
            COLORTERM=<not set>
            LANG=<not set>
            LC_ALL=<not set>
            LESS='-R -F'
            MANPAGER=<not set>
            NO_COLOR=''
            PAGER=<not set>
            SHELL=<not set>
            TERM=<not set>
            XDG_CACHE_HOME=<not set>
            XDG_CONFIG_HOME=<not set>
            ```

            #### System Config file

            Could not read contents of '/etc/bat/config': No such file or directory (os error 2).

            #### Config file

            ```
            # mine
            --tabs=2
            ```

            #### Custom assets metadata

            Could not read contents of '{Path.Combine("/cache/bat", "metadata.yaml")}': No such file or directory (os error 2).

            #### Custom assets

            - B.txt2, 1 bytes
            - b.txt, 5 bytes
            - link
            - sub/

            #### Detected terminal color scheme

            not detected

            #### Compile time information

            - Runtime: Example 10
            - Endian: little

            #### Less version

            ```
            > less --version
            less 710 (PCRE2 regular expressions)
            ```



            """.ReplaceLineEndings("\n");
        Assert.AreEqual(expected, result.Output);
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Error);
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_DiagnosticOnWindows_UsesWindowsPathsAndQuotes()
    {
        BatTestSystem system = new() { Windows = true };
        system.Variables["LESS"] = "-R -F";
        system.UserFiles.Directories["/cache/bat"] = [new("sub", null, true)];

        string report = system.Run("--diagnostic").Output;

        StringAssert.Contains(report, "\nLESS=\"-R -F\"\n");
        StringAssert.Contains(report, "\n#### Custom assets\n\n- sub\\\n\n");
        StringAssert.Contains(report, @"'C:\ProgramData\bat\config'");
        Assert.DoesNotContain("#### Less version", report);
    }

    [TestMethod]
    public void Run_DiagnosticInAnMsysShell_QuotesForAUnixShell()
    {
        BatTestSystem system = new() { Windows = true };
        system.Variables["MSYSTEM"] = "MINGW64";
        system.Variables["LESS"] = "-R -F";

        StringAssert.Contains(system.Run("--diagnostic").Output, "\nLESS='-R -F'\n");
    }

    [TestMethod]
    public void Run_DiagnosticConfigFileNotUtf8_SaysSo()
    {
        BatTestSystem system = new();
        string config = Path.Combine("/config/bat", "config");
        system.UserFiles.Files[config] = [0x23, 0xff, 0x0a];

        StringAssert.Contains(system.Run("--diagnostic").Output, $"\n#### Config file\n\nCould not read contents of '{config}': stream did not contain valid UTF-8.\n\n");
    }

    [TestMethod]
    [DataRow("missing", "'/cache/bat' not found\n")]
    [DataRow("empty", "'/cache/bat' is empty\n")]
    [DataRow("file", "'/cache/bat' not read: Not a directory (os error 20)\n")]
    public void Run_DiagnosticCacheDirectoryWithNothingToList_SaysWhy(string state, string expected)
    {
        BatTestSystem system = new();
        if (state == "empty")
        {
            system.UserFiles.Directories["/cache/bat"] = [];
        }
        else if (state == "file")
        {
            system.UserFiles.Errors["/cache/bat"] = "Not a directory (os error 20)";
        }

        StringAssert.Contains(system.Run("--diagnostic").Output, $"\n#### Custom assets\n\n{expected}\n#### Detected");
    }

    [TestMethod]
    [DataRow("\u001b]10;rgb:ffff/ffff/ffff\u001b\\\u001b]11;rgb:0000/0000/0000\u001b\\\u001b[?6c", "dark")]
    [DataRow("\u001b]10;rgb:0000/0000/0000\u001b\\\u001b]11;rgb:ffff/ffff/ffff\u001b\\\u001b[?6c", "light")]
    public void Run_DiagnosticAtATerminalThatAnswers_NamesItsColourScheme(string answer, string expected)
    {
        BatTestSystem system = new() { Terminal = new FakeBatTerminal(answer) };
        system.Variables["TERM"] = "xterm";

        StringAssert.Contains(system.Run("--diagnostic").Output, $"\n#### Detected terminal color scheme\n\n{expected}\n\n");
    }

    [TestMethod]
    [DataRow("other -x", "/bin/other")]
    [DataRow("\"unclosed", "/bin/less")]
    [DataRow("builtin", "/bin/less")]
    [DataRow("", "/bin/less")]
    public void Run_Diagnostic_AsksTheChosenPagerForItsVersion(string pager, string expected)
    {
        BatTestSystem system = new();
        system.Variables["PATH"] = "/bin";

        string report = system.Run("--diagnostic", "--pager", pager).Output;

        CollectionAssert.AreEqual(new[] { expected }, system.Pagers.AskedForVersion);
        StringAssert.Contains(report, $"\n> {Path.GetFileName(expected)} --version\n");
    }

    [TestMethod]
    public void Run_DiagnosticOnWindows_NamesThePagersPath()
    {
        const string Less = @"C:\tools\less.exe";
        BatTestSystem system = new() { Windows = true };
        system.Variables["PATH"] = @"C:\tools";
        _ = system.Pagers.Programs.Add(Less);

        StringAssert.Contains(system.Run("--diagnostic").Output, $"\n> {Less} --version\n");
    }

    [TestMethod]
    public void Run_DiagnosticPagerFails_GivesWhatItWroteAndItsExitCode()
    {
        BatTestSystem system = new();
        system.Variables["PATH"] = "/bin";
        system.Pagers.Version = new PagerVersionAnswer(3, "out\n", "err\n\n");

        StringAssert.Contains(system.Run("--diagnostic").Output, "\n#### Less version\n\n```\n> less --version\nout\nerr\n```\nCommand failed with exit code 3.\n\n\n");
    }

    [TestMethod]
    [DataRow("/bin", "Could not run command 'less'\n")]
    [DataRow("/none", "Could not run command 'less': No such file or directory (os error 2)\n")]
    public void Run_DiagnosticPagerCannotRun_SaysSo(string path, string expected)
    {
        BatTestSystem system = new();
        system.Variables["PATH"] = path;
        system.Pagers.Version = null;

        StringAssert.Contains(system.Run("--diagnostic").Output, $"\n#### Less version\n\n{expected}\n");
    }

    [TestMethod]
    public void Run_DiagnosticWhereSideEffectsAreRefused_RunsNoPagerAndAsksNoTerminal()
    {
        FakeBatTerminal terminal = new();
        BatTestSystem system = new() { Terminal = terminal };
        system.Variables["PATH"] = "/bin";
        system.Variables["TERM"] = "xterm";
        using SideEffectRefusalScope refusal = SideEffectGate.StartRefusing();

        BatRunResult result = system.Run("--diagnostic");

        Assert.AreEqual(0, result.ExitCode);
        Assert.DoesNotContain("#### Less version", result.Output);
        StringAssert.Contains(result.Output, "\nnot detected\n");
        Assert.IsEmpty(system.Pagers.AskedForVersion);
        Assert.IsEmpty(terminal.Events);
        Assert.IsNull(refusal.FirstRefusal);
    }

    [TestMethod]
    public void Read_ThisMachine_NamesItsSystemAndRuntime()
    {
        BatPlatform platform = SystemBatPlatform.Read();

        Assert.IsFalse(string.IsNullOrWhiteSpace(platform.OperatingSystem) || string.IsNullOrWhiteSpace(platform.Kernel));
        StringAssert.StartsWith(platform.ProgramFacts[0], "Runtime: .NET 10.");
    }
}
