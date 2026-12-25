using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>Bat.md's "Errors and exit codes" table, row by row, and the other runtime errors measured beside it.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    public void Run_UnknownThemeWithoutColour_SucceedsSilently()
    {
        BatRunResult result = new BatTestSystem().Run("--theme=nosuch", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_MissingFileAmongOthers_ReportsItAndPrintsTheRestExitingOne()
    {
        BatRunResult result = new BatTestSystem().Run("missing.txt", "a.txt");

        Assert.AreEqual(new BatRunResult(1, "a\nb\n", BatRunResult.ErrorPrefix + "'missing.txt': No such file or directory (os error 2)\n"), result);
    }

    [TestMethod]
    public void Run_MissingFileDecorated_KeepsTheNextFileAfterTheFirst()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=header", "missing.txt", "a.txt"]);

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual("\nFile: a.txt\na\nb\n", result.Output);
    }

    [TestMethod]
    public void Run_UnknownLanguage_ReportsUnknownSyntaxExitingOne()
    {
        BatRunResult result = new BatTestSystem().Run("-l", "nosuchlang", "a.txt");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "unknown syntax: 'nosuchlang'\n"), result);
    }

    [TestMethod]
    public void Run_UnknownLanguageDecoratedWithStripAnsiAuto_ReportsUnknownSyntax()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "--strip-ansi=auto", "-l", "nosuch", "a.txt"]);

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "unknown syntax: 'nosuch'\n"), result);
    }

    [TestMethod]
    public void Run_UnknownLanguageDecoratedWithoutColourOrStripping_ChecksNoSyntax()
    {
        BatRunResult result = new BatTestSystem().Run([.. Decorated, "--style=plain", "-l", "nosuch", "a.txt"]);

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("-r", "x")]
    [DataRow("-H", "y")]
    public void Run_BadLineRange_ReportsRustsParseErrorExitingOne(string option, string value)
    {
        BatRunResult result = new BatTestSystem().Run(option, value, "a.txt");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "invalid digit found in string\n"), result);
    }

    [TestMethod]
    public void Run_MapSyntaxWithoutAColon_ReportsTheFormatExitingOne()
    {
        BatRunResult result = new BatTestSystem().Run("-m", "foo", "a.txt");

        Assert.AreEqual(
            new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "Invalid syntax mapping. The format of the -m/--map-syntax option is '<glob-pattern>:<syntax-name>'. For example: '*.cpp:C++'.\n"),
            result);
    }

    [TestMethod]
    public void Run_FileNamesDifferInNumberFromFiles_ReportsItExitingOne()
    {
        BatRunResult result = new BatTestSystem().Run("--file-name", "x", "a.txt", "a.txt");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "Must be one file name per input type.\n"), result);
    }

    // Measured with bat 0.27.0 on Windows and on Linux x64, from a config file: no command line of either can hold a NUL.
    [TestMethod]
    [DataRow(true, "strings passed to WinAPI cannot contain NULs")]
    [DataRow(false, "file name contained an unexpected NUL byte")]
    public void Run_FileNameWithANul_IsReportedAndTheOthersArePrinted(bool windows, string reason)
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "a\n");
            using StringWriter output = new();
            using StringWriter error = new();
            BatSystem system = new BatTestSystem { Windows = windows }.ToSystem() with { Files = new DiskBatFiles(windows) };

            int exitCode = new BatCommand(system).Run(new SnipInvocation([file, "\0", file], TextReader.Null, output, error, CancellationToken.None));

            Assert.AreEqual((1, "a\na\n", BatRunResult.ErrorPrefix + $"'^@': {reason}\n"), (exitCode, output.ToString(), error.ToString()));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void Run_ThemeAutoSystem_WarnsThatItIsOnlyForMacOs()
    {
        BatRunResult result = new BatTestSystem().Run("--theme=auto:system", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", BatRunResult.WarningPrefix + "Theme 'auto:system' is only supported on macOS, using default.\n"), result);
    }

    [TestMethod]
    public void Run_UnclosedQuoteInBatOpts_ReportsTheConfigurationExitingOne()
    {
        BatTestSystem system = new();
        system.Variables["BAT_OPTS"] = "--style='numbers";

        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "Could not parse configuration file\n"), result);
    }

    [TestMethod]
    public void Run_ConfigFile_IsReadFromTheConfigDirectory()
    {
        BatTestSystem system = new();
        system.TextFiles[Path.Combine("/config/bat", "config")] = "--decorations=always\n--style=numbers\n";

        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   2 b\n", string.Empty), result);
    }
}
