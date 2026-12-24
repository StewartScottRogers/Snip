using System.Globalization;
using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs the pinned fzf 0.76.0 and <c>snip fuzzy</c> on the same <see cref="FzfFinderCase"/> and keys under
/// <see cref="PtyDriver"/>, and compares the exit code, the bytes on standard output and the last screen, cell by cell
/// with colours and attributes. Never the raw terminal bytes, which depend on timing (ADR-0161).
/// </summary>
internal static class FzfFinderComparer
{
    /// <summary>The file, in the run's own folder, whose creation lets <see cref="FzfFinderCase.LateCandidates"/> through.</summary>
    public const string LateCandidatesSignal = "late-candidates-due";

    /// <summary>The <c>snip</c> executable under test.</summary>
    public static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private const int ShownCellLimit = 20;

    private const string LateCandidatesFile = "late-candidates";

    // $1 is the signal and $2 the late candidates; the rest is the finder's command line.
    private const string FeedLateCandidates =
        "signal=$1; late=$2; shift 2; { cat; until [ -e \"$signal\" ]; do sleep 0.02; done; cat \"$late\"; } | \"$@\"";

    // Bash, because dash does not ignore this signal when it is told to.
    private const string IgnoreChildExitSignal = "trap '' CHLD; exec \"$0\" \"$@\"";

    /// <summary>Gives the pinned fzf, or ends the test Inconclusive where the finder cannot be driven or fzf is not installed.</summary>
    /// <returns>The path of fzf 0.76.0.</returns>
    public static string RequireFzf()
    {
        string? fzf = UpstreamEnvironment.Find("fzf", Environment.GetEnvironmentVariable);
        string? unavailable = PtyDriver.FindUnavailableReason()
            ?? (fzf is null ? $"fzf is not installed: set {UpstreamEnvironment.VariableName("fzf")} with Set-DifferentialEnvironment.ps1." : null);
        if (unavailable is not null)
        {
            Assert.Inconclusive(unavailable);
        }

        return fzf!;
    }

    /// <summary>Fails the test when fzf and <c>snip fuzzy</c> differ, or when either has not ended as <see cref="FzfFinderCase.EndsWhileOpen"/> says.</summary>
    /// <param name="finderCase">What both run on.</param>
    /// <param name="script">The keys, each after a wait for the screen the keys before it lead to.</param>
    /// <param name="cancellation">Ends the runs.</param>
    /// <returns>fzf's result, for the test to check that the case reached what it is about.</returns>
    public static Task<PtyResult> AssertMatchesFzfAsync(FzfFinderCase finderCase, PtyScript script, CancellationToken cancellation) =>
        AssertMatchesFzfAsync(finderCase, _ => script, cancellation);

    /// <summary>As the other overload, for a script that needs the folder its run works in.</summary>
    /// <param name="finderCase">What both run on.</param>
    /// <param name="scriptInFolder">Makes the script of one run from the path of its folder, the working folder of the finder.</param>
    /// <param name="cancellation">Ends the runs.</param>
    /// <returns>fzf's result.</returns>
    public static async Task<PtyResult> AssertMatchesFzfAsync(FzfFinderCase finderCase, Func<string, PtyScript> scriptInFolder, CancellationToken cancellation)
    {
        string fzf = RequireFzf();
        PtyResult upstream = await RunAsync("fzf", [fzf, .. finderCase.Arguments], finderCase, scriptInFolder, cancellation);
        PtyResult snip = await RunAsync("snip fuzzy", [SnipExecutablePath, "fuzzy", .. finderCase.Arguments], finderCase, scriptInFolder, cancellation);

        string differences = ProcessResultComparer.DescribeDifferences(WithoutScreen(upstream), WithoutScreen(snip))
            + DescribeScreenDifferences("last screen", upstream.FinalFrame, snip.FinalFrame)
            + DescribeScreenDifferences("screen left behind", upstream.PrimaryFrame, snip.PrimaryFrame);
        Assert.AreEqual(string.Empty, differences, $"fzf {string.Join(' ', finderCase.Arguments)}");
        return upstream;
    }

    private static async Task<PtyResult> RunAsync(
        string name,
        string[] commandLine,
        FzfFinderCase finderCase,
        Func<string, PtyScript> scriptInFolder,
        CancellationToken cancellation)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-conformance-finder-");
        try
        {
            if (finderCase.StartsWithChildExitSignalIgnored)
            {
                commandLine = ["/usr/bin/env", "bash", "-c", IgnoreChildExitSignal, .. commandLine];
            }

            if (finderCase.LateCandidates is ReadOnlyMemory<byte> late)
            {
                await File.WriteAllBytesAsync(Path.Combine(folder.FullName, LateCandidatesFile), late, cancellation);
                commandLine = ["/bin/sh", "-c", FeedLateCandidates, "sh", LateCandidatesSignal, LateCandidatesFile, .. commandLine];
            }

            ProcessCommand command = new(commandLine[0], commandLine[1..], folder.FullName)
            {
                StandardInput = finderCase.Candidates,
                Environment = finderCase.Environment,
            };
            PtyResult result = await new PtyDriver(finderCase.Size).RunAsync(command, scriptInFolder(folder.FullName), cancellation);
            Assert.AreEqual(finderCase.EndsWhileOpen, result.WasKilled, $"{name} {(result.WasKilled ? "did not exit" : "exited")}. The screen was:\n{result.FinalFrame}");
            return result;
        }
        catch (Exception failure) when (failure is TimeoutException or InvalidOperationException)
        {
            throw new AssertFailedException($"{name}: {failure.Message}", failure);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // Standard error shares the terminal with the screen, so it shows there.
    private static ProcessResult WithoutScreen(PtyResult result) => new(result.ExitCode, result.StandardOutput, ReadOnlyMemory<byte>.Empty);

    private static string DescribeScreenDifferences(string screen, ScreenFrame upstream, ScreenFrame snip)
    {
        if (upstream.Equals(snip))
        {
            return string.Empty;
        }

        List<string> cells =
        [
            .. from row in Enumerable.Range(0, upstream.Size.Rows)
               from column in Enumerable.Range(0, upstream.Size.Columns)
               where upstream[row, column] != snip[row, column]
               select string.Create(CultureInfo.InvariantCulture, $"  row {row}, column {column}: fzf {Describe(upstream[row, column])}, snip {Describe(snip[row, column])}"),
        ];
        StringBuilder report = new();
        report.Append(CultureInfo.InvariantCulture, $"{screen}: {cells.Count} cells differ\n").AppendJoin('\n', cells.Take(ShownCellLimit));
        return report.Append(CultureInfo.InvariantCulture, $"\nfzf:\n{upstream}\nsnip:\n{snip}\n").ToString();
    }

    private static string Describe(ScreenCell cell) =>
        $"'{cell.Grapheme}' {Describe(cell.Style.Foreground)} on {Describe(cell.Style.Background)} {cell.Style.Attributes}";

    private static string Describe(TerminalColour colour) => string.Create(CultureInfo.InvariantCulture, $"{colour.Kind} {colour.Value}");
}
