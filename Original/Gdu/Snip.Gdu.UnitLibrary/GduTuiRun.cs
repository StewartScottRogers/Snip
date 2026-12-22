using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk</c> in the terminal UI: what the UI shows - a scan or an imported JSON export - and what is printed
/// once it has given the terminal back.
/// </summary>
/// <param name="environment">The machine.</param>
/// <param name="invocation">The run's streams.</param>
/// <param name="options">The parsed options.</param>
internal sealed class GduTuiRun(GduEnvironment environment, SnipInvocation invocation, GduOptions options)
{
    private const string OpenFailurePrefix = "opening input file: ";
    private const string ReadFailurePrefix = "reading analysis: ";

    // gdu resets the terminal's progress indicator on standard error as it quits (clearTerminalProgress).
    private const string ClearProgressIndicator = "\e]9;4;0;0\e\\";

    /// <summary>Scans and lists the roots.</summary>
    /// <param name="scan">Scans the roots with a filter.</param>
    /// <param name="filter">Which entries to keep.</param>
    /// <param name="paths">The paths as given.</param>
    /// <param name="roots">The same, absolute.</param>
    /// <returns>gdu's exit code.</returns>
    public int Scan(Func<IScanFilter, ScanOutcome> scan, IScanFilter filter, IReadOnlyList<string> paths, IReadOnlyList<string> roots)
    {
        // gdu checks the roots before it takes the terminal.
        if (ScanRoots.Resolve(paths, environment.ScanFiles).Error is string error)
        {
            return GduExit.Failure(invocation, error);
        }

        return End(NewTui().Scan(new ScanTreeLoad(scan, filter, roots), invocation.Cancellation));
    }

    /// <summary>Lists an imported export; one that could not be read is an error shown in the UI, one that could not be opened is not.</summary>
    /// <param name="imported">What reading the export gave.</param>
    /// <returns>gdu's exit code.</returns>
    public int Browse(JsonImportOutcome imported)
    {
        string? error = imported.ErrorMessage;
        if (error is not null && error.StartsWith(OpenFailurePrefix, StringComparison.Ordinal))
        {
            return GduExit.Failure(invocation, error);
        }

        string? shown = error is null ? null : "Error reading file: " + error.Replace(ReadFailurePrefix, string.Empty, StringComparison.Ordinal);
        return End(NewTui().Browse(new TreeLoadResult(imported.Root, shown), invocation.Cancellation));
    }

    // A scanned name may hold any character: a control character is not sent to the terminal (gdu's sanitizePathForDisplay).
    private static string WithoutControls(string path) => string.Concat(path.Select(character => char.IsControl(character) ? '\uFFFD' : character));

    private GduTui NewTui()
    {
        TextListingOptions sizes = BlockSizeSetting.ApplyFromEnvironment(new TextListingOptions { UseSIPrefix = options.Si }, environment.ReadVariable);
        GduTuiOptions tuiOptions = new()
        {
            ShowApparentSize = options.ShowApparentSize,
            ShowRelativeSize = options.ShowRelativeSize,
            ShowItemCount = options.ShowItemCount,
            ShowModificationTime = options.ShowMTime,
            ShowSymlinkTarget = options.ShowSymlinkTarget,
            UseColours = !options.NoColor,
            UseUnicodeBars = !options.NoUnicode,
            ConfirmQuit = !options.NoConfirmQuit,
            InterruptQuits = options.CtrlCQuits,
            SizeText = sizes,
            DirectorySeparator = environment.ScanFiles.DirectorySeparator,
            TimeZone = environment.TimeZone,
        };
        return new GduTui(tuiOptions, environment.Terminal);
    }

    private int End(GduTuiOutcome outcome)
    {
        if (outcome.Error is not null)
        {
            return GduExit.Failure(invocation, "error creating screen: " + outcome.Error);
        }

        if (outcome.ClearsProgressIndicator)
        {
            invocation.Error.Write(ClearProgressIndicator);
        }

        if (outcome.PrintedPath is not null)
        {
            invocation.Output.Write(WithoutControls(outcome.PrintedPath) + "\n");
        }

        return GduExit.Success;
    }
}
