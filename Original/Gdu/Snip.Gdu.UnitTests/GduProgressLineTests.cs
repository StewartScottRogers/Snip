using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu;

/// <summary>
/// gdu 6.0.0's progress line of <c>snip disk</c>, each byte as gdu wrote it to a pseudo-terminal (ADR-0414). The clock ticks when a
/// test says so, and the scan goes on once the line is written.
/// </summary>
[TestClass]
public sealed class GduProgressLineTests
{
    private const string ListingOfT =
        "    \u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/a\u001b[0;22m\n"
        + "      \u001b[33;1m300\u001b[0;22m B \u001b[34;1m/.h\u001b[0;22m\n"
        + "        \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/c\u001b[0;22m\n";

    private const string TotalOfT = "\u001b[33;1m6.2\u001b[0;22m KiB t\n";
    private const string EscapeBlank = "\r\u001b[2K";
    private const string Writing = EscapeBlank + "\r ⠇ Writing output file..." + EscapeBlank;

    private static readonly string ScanBlank = "\r" + new string(' ', 100);
    private static readonly string ReadingBlank = "\r" + new string(' ', 40);
    private static readonly string Reading = ReadingBlank + "\r ⠇ Reading analysis from file..." + ReadingBlank + "\r";

    private readonly GduTestMachine _machine = new() { OutputIsTerminal = true };

    [TestMethod]
    [DataRow("-na", "t", ListingOfT)]
    [DataRow("-sa", "t", TotalOfT)]
    [DataRow("-nac", "t", "    5.9 KiB /a\n      300 B /.h\n        1 B /c\n")]
    [DataRow("-nau", "t", ListingOfT)]
    public void Run_ScanTooShortForALine_BlanksTheLineBeforeTheListing(string option, string root, string listing) =>
        Assert.AreEqual((0, ScanBlank + "\r" + listing, string.Empty), _machine.Run(option, root));

    [TestMethod]
    [DataRow(true, "-npa", "t", ListingOfT)]
    [DataRow(true, "-na", "t/a/one.txt", "\u001b[33;1m1000\u001b[0;22m B one.txt\n")]
    [DataRow(false, "-na", "t", "    5.9 KiB /a\n      300 B /.h\n        1 B /c\n")]
    public void Run_NoProgressOptionOneFileOrAPipe_WritesNothingBeforeTheListing(bool terminal, string option, string root, string listing)
    {
        _machine.OutputIsTerminal = terminal;

        Assert.AreEqual((0, listing, string.Empty), _machine.Run(option, root));
        Assert.IsEmpty(_machine.Clock.TimerPeriods);
    }

    [TestMethod]
    [DataRow("-n", "\u001b[31;1m7\u001b[0;22m size: \u001b[33;1m12.3\u001b[0;22m KiB", "⠇⠏")]
    [DataRow("-nc", "7 size: 12.3 KiB", "⠇⠏")]
    [DataRow("-nu", "\u001b[31;1m7\u001b[0;22m size: \u001b[33;1m12.3\u001b[0;22m KiB", "-\\")]
    [DataRow("--no-prefix", "\u001b[31;1m7\u001b[0;22m size: \u001b[33;1m12600\u001b[0;22m", "⠇⠏")]
    public void Run_LongerScan_WritesTheLineAgainAtEachTick(string option, string countAndSize, string frames)
    {
        List<string> writes = RunTickingAt("/work/t/c", 2, option, "--sequential", "t").Output;

        Assert.AreEqual(ScanBlank + $"\r {frames[0]} Scanning... Total items: " + countAndSize, writes[0]);
        Assert.AreEqual(ScanBlank + $"\r {frames[1]} Scanning... Total items: " + countAndSize, writes[1]);
        Assert.AreEqual(ScanBlank + "\r", writes[2]);
        Assert.HasCount(4, writes);
        CollectionAssert.AreEqual(new[] { TimeSpan.FromMilliseconds(100) }, _machine.Clock.TimerPeriods);
    }

    [TestMethod]
    public void Run_SpinnerPastItsLastFrame_StartsAgain()
    {
        List<string> writes = RunTickingAt("/work/t", 5, "-nu", "t").Output;

        Assert.AreEqual("-\\|/-", string.Concat(writes.Take(5).Select(write => write[ScanBlank.Length + 2])));
    }

    [TestMethod]
    public void Run_ThousandsOfItems_AreCountedWithSeparators()
    {
        _machine.Disk.AddDirectory("/work/many").AddDirectory("/work/many/z");
        for (int number = 0; number < 1233; number++)
        {
            _machine.Disk.AddFile($"/work/many/f{number}", 0);
        }

        List<string> writes = RunTickingAt("/work/many/z", 1, "-nc", "--sequential", "many").Output;

        Assert.AreEqual(ScanBlank + "\r ⠇ Scanning... Total items: 1,234 size: 0 B", writes[0]);
    }

    [TestMethod]
    public void Run_RootNotThere_WritesOnlyTheError() =>
        Assert.AreEqual((1, string.Empty, "Error: stat /work/nosuch: no such file or directory\n"), _machine.Run("-n", "nosuch"));

    [TestMethod]
    public void Run_DirectoryThatCannotBeRead_BlanksTheLineBeforeTheWarning()
    {
        _machine.Disk.MakeUnreadable("/work/t/c", "permission denied");
        List<string> written = [];
        RecordingWriter output = new(text => written.Add(text));
        RecordingWriter error = new(text => written.Add(text));

        Run(output, error, CancellationToken.None, "-ns", "t");

        Assert.AreEqual(ScanBlank + "\r", written[0]);
        Assert.AreEqual("gdu: cannot read directory '/work/t/c': Permission denied\n", written[1]);
    }

    [TestMethod]
    [DataRow(true, "-n")]
    [DataRow(false, "-n")]
    [DataRow(true, "-o", "x.json")]
    [DataRow(false, "-o", "x.json")]
    public void Run_CancelledScan_LeavesNoLine(bool isLineShown, params string[] arguments)
    {
        using TemporaryDirectory directory = new();
        string[] named = [.. arguments.Select(argument => argument == "x.json" ? directory[argument] : argument)];
        using CancellationTokenSource cancelling = new();
        using SemaphoreSlim written = new(0);
        RecordingWriter output = new(_ => written.Release());
        _machine.Disk.OnReadDirectory = path =>
        {
            if (path == "/work/t/a")
            {
                TickAndWait(isLineShown ? 1 : 0, written);
                cancelling.Cancel();
            }
        };

        Assert.Throws<OperationCanceledException>(() => Run(output, TextWriter.Null, cancelling.Token, [.. named, "--sequential", "t"]));

        string blank = arguments[0] == "-o" ? EscapeBlank : ScanBlank + "\r";
        Assert.HasCount(isLineShown ? 2 : 0, output.Writes);
        Assert.AreEqual(isLineShown ? blank : null, output.Writes.LastOrDefault());
    }

    [TestMethod]
    public void ScanForListing_TotalsBeingAddedUp_SaysSo()
    {
        List<string> writes = ScanAndTick("t", line => line.ScanForListing);

        CollectionAssert.AreEqual(new[] { ScanBlank + "\r ⠇ Calculating disk usage...", ScanBlank + "\r" }, writes);
    }

    [TestMethod]
    [DataRow("t", 1)]
    [DataRow("t/a/one.txt", 2)]
    public void ScanForExport_LineShown_IsBlankedOnlyWhenThereIsNoDirectoryToExport(string root, int count)
    {
        List<string> writes = ScanAndTick(root, line => line.ScanForExport);

        CollectionAssert.AreEqual(new[] { EscapeBlank + "\r ⠇ Calculating disk usage...", EscapeBlank }.Take(count).ToArray(), writes);
    }

    // Scans, and lets the clock tick when the totals are there but the scan has not returned.
    private List<string> ScanAndTick(string root, Func<GduProgressLine, Func<Func<ScanOutcome>, ScanOutcome>> scanWith)
    {
        using SemaphoreSlim written = new(0);
        RecordingWriter output = new(_ => written.Release());
        SnipInvocation invocation = new([], TextReader.Null, output, TextWriter.Null, CancellationToken.None);
        GduProgressLine line = GduProgressLine.Choose(new GduOptions(), _machine.Environment(), invocation, new TextListingOptions())!;
        DirectoryScanner scanner = new(_machine.Disk, new AllOfScanFilter([]), new ScanOptions { Tally = line.Tally });

        scanWith(line)(() =>
        {
            ScanOutcome outcome = scanner.ScanAsync([root], CancellationToken.None).GetAwaiter().GetResult();
            TickAndWait(1, written);
            return outcome;
        });
        return output.Writes;
    }

    [TestMethod]
    public void Run_ExportAtATerminal_SaysThatItIsWritten()
    {
        using TemporaryDirectory directory = new();

        Assert.AreEqual((0, Writing, string.Empty), _machine.Run("-c", "-o", directory["x.json"], "t"));
        Assert.AreEqual(1, _machine.ConsoleEscapesEnabled);
        StringAssert.StartsWith(File.ReadAllText(directory["x.json"]), "[1,2,{\"progname\":\"gdu\"");
    }

    [TestMethod]
    public void Run_LongerScanForAnExport_WritesTheScansLineWithSizesOfTheirOwnUnit()
    {
        using TemporaryDirectory directory = new();

        List<string> writes = RunTickingAt("/work/t/c", 1, "-ck", "--no-prefix", "--sequential", "-o", directory["x.json"], "t").Output;

        CollectionAssert.AreEqual(
            new[] { EscapeBlank + "\r ⠇ Scanning... Total items: 7 size: 12.3 KiB", EscapeBlank + "\r ⠇ Writing output file...", EscapeBlank }, writes);
    }

    [TestMethod]
    public void Run_ExportThatCannotBeWritten_BlanksTheLineBeforeTheError()
    {
        using TemporaryDirectory directory = new();
        string gone = Directory.CreateDirectory(directory["gone"]).FullName;
        _machine.Disk.OnReadDirectory = path =>
        {
            if (path == "/work/t")
            {
                Directory.Delete(gone);
            }
        };

        (int exitCode, string output, string error) = _machine.Run("-o", Path.Join(gone, "x.json"), "t");

        Assert.AreEqual((1, Writing), (exitCode, output));
        StringAssert.StartsWith(error, "Error: scanning dir: opening output file: ");
    }

    [TestMethod]
    public void Run_ExportToStandardOutput_IsTheSameAtATerminalAsInAPipe()
    {
        string[] arguments = ["-o", "-", "t"];

        (int ExitCode, string Output, string Error) atTerminal = _machine.Run(arguments);

        Assert.AreEqual(new GduTestMachine().Run(arguments), atTerminal);
        Assert.IsEmpty(_machine.Clock.TimerPeriods);
    }

    [TestMethod]
    public void Run_InputFileAtATerminal_SaysThatItIsRead()
    {
        string export = new GduTestMachine().Run("-o", "-", "t").Output;
        _machine.OpenAnalysisFile = (_, windows) => new JsonAnalysisInput(true, () => JsonAnalysisReader.Read(export, windows));

        Assert.AreEqual((0, Reading + ListingOfT, string.Empty), _machine.Run("-na", "-f", "in.json"));
        Assert.AreEqual((0, Reading + ListingOfT, string.Empty), _machine.RunWithInput(export, "-na", "-f", "-"));
        Assert.AreEqual((0, ListingOfT, string.Empty), _machine.Run("-npa", "-f", "in.json"));
    }

    [TestMethod]
    public void Run_InputFileThatIsNoExport_BlanksTheLineBeforeTheError()
    {
        (int exitCode, string output, string error) = _machine.RunWithInput("xyz", "-n", "-f", "-");

        Assert.AreEqual((1, Reading, "Error: reading analysis: invalid character 'x' looking for beginning of value\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_InputFileThatCannotBeOpened_WritesOnlyTheError() =>
        Assert.AreEqual((1, string.Empty, "Error: opening input file: open no.json: no such file or directory\n"), _machine.Run("-n", "-f", "no.json"));

    /// <summary>gdu looks at the roots and opens the export before it shows any progress, so however long that takes no line comes before the error (BL-957).</summary>
    [TestMethod]
    [DataRow("scanning dir: exporting a file is not supported: /work/t/a/one.txt", "-o", "x.json", "t/a/one.txt")]
    [DataRow("stat /work/nosuch: no such file or directory", "-o", "x.json", "nosuch")]
    [DataRow("stat /work/nosuch: no such file or directory", "-n", "nosuch")]
    [DataRow("stat /work/nosuch: no such file or directory", "-n", "t", "nosuch")]
    [DataRow("opening input file: open e\\x1b.json: no such file or directory", "-n", "-f", "e\u001b.json")]
    public void Run_ErrorBeforeTheWork_StartsNoProgressLine(string message, params string[] arguments)
    {
        using TemporaryDirectory directory = new();
        _machine.ErrorIsTerminal = true;

        (int exitCode, string output, string error) = _machine.Run([.. arguments.Select(argument => argument == "x.json" ? directory[argument] : argument)]);

        Assert.AreEqual((1, string.Empty, $"Error: {message}\n"), (exitCode, output, error));
        Assert.IsEmpty(_machine.Clock.TimerPeriods);
    }

    [TestMethod]
    public void Run_WarningAfterALineWasShown_ShowsControlCharactersAsText()
    {
        string name = "/work/t/e\u001b[2J\n";
        _machine.Disk.AddDirectory(name).MakeUnreadable(name, "permission denied");
        using SemaphoreSlim shown = new(0);
        List<string> written = [];
        RecordingWriter output = new(text =>
        {
            written.Add(text);
            shown.Release();
        });
        _machine.ErrorIsTerminal = true;
        _machine.Disk.OnReadDirectory = path => TickAndWait(path == "/work/t/c" ? 1 : 0, shown);

        Run(output, new RecordingWriter(written.Add), CancellationToken.None, "-ns", "--sequential", "t");

        StringAssert.StartsWith(written[0], ScanBlank + "\r ⠇ Scanning...");
        Assert.AreEqual(ScanBlank + "\r", written[1]);
        Assert.AreEqual("gdu: cannot read directory '/work/t/e\\x1b[2J\\n': Permission denied\n", written[2]);
    }

    [TestMethod]
    public void Run_LongerReading_WritesTheLineAtEachTick()
    {
        using SemaphoreSlim written = new(0);
        RecordingWriter output = new(_ => written.Release());
        string export = new GduTestMachine().Run("-o", "-", "t").Output;
        _machine.OpenAnalysisFile = (_, windows) => new JsonAnalysisInput(true, () =>
        {
            TickAndWait(2, written);
            return JsonAnalysisReader.Read(export, windows);
        });

        Run(output, TextWriter.Null, CancellationToken.None, "-ns", "-f", "in.json");

        CollectionAssert.AreEqual(
            new[] { ReadingBlank + "\r ⠇ Reading analysis from file...", ReadingBlank + "\r ⠏ Reading analysis from file...", ReadingBlank + "\r" },
            output.Writes.Take(3).ToArray());
    }

    [TestMethod]
    public void Run_Database_ShowsTheScanButNotTheLoading()
    {
        using TemporaryDirectory directory = new();
        string database = directory["x.sqlite"];

        Assert.AreEqual((0, ScanBlank + "\r" + ListingOfT, string.Empty), _machine.Run("-na", "--db", database, "t"));
        Assert.AreEqual((0, ListingOfT, string.Empty), _machine.Run("-na", "--db", database, "-r", "t"));
        Assert.AreEqual((0, Writing, string.Empty), _machine.Run("--db", database, "-r", "-o", directory["x.json"], "t"));
    }

    [TestMethod]
    public void Run_TerminalGoneWhileItScans_ReportsItOnceTheScanIsOver()
    {
        using SemaphoreSlim tried = new(0);
        RecordingWriter output = new(_ =>
        {
            tried.Release();
            throw new IOException("gone");
        });

        _machine.Disk.OnReadDirectory = path => TickAndWait(path == "/work/t/c" ? 1 : 0, tried);

        IOException failure = Assert.ThrowsExactly<IOException>(() => Run(output, TextWriter.Null, CancellationToken.None, "-n", "t"));

        Assert.AreEqual("gone", failure.Message);
    }

    // Runs the command with the clock ticking while the scan is about to read a directory.
    private (int ExitCode, List<string> Output) RunTickingAt(string directory, int ticks, params string[] arguments)
    {
        using SemaphoreSlim written = new(0);
        RecordingWriter output = new(_ => written.Release());
        _machine.Disk.OnReadDirectory = path => TickAndWait(path == directory ? ticks : 0, written);
        return (Run(output, TextWriter.Null, CancellationToken.None, arguments), output.Writes);
    }

    private void TickAndWait(int ticks, SemaphoreSlim written)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            _machine.Clock.Tick();
            Assert.IsTrue(written.Wait(TimeSpan.FromSeconds(60)), "No line was written at the tick.");
        }
    }

    private int Run(TextWriter output, TextWriter error, CancellationToken cancellation, params string[] arguments) =>
        _machine.Command().Run(new SnipInvocation(arguments, TextReader.Null, output, error, cancellation));


}
