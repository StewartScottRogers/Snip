using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

/// <summary>A scan that runs beside the UI, which shows its progress and can stop it, keeping what was found.</summary>
public sealed class ScanTreeLoad
{
    private readonly Func<IScanFilter, ScanOutcome> scan;
    private readonly ScanProgressFilter filter;

    /// <summary>Initializes a new instance of the <see cref="ScanTreeLoad"/> class.</summary>
    /// <param name="scan">Scans the roots with the filter it is given.</param>
    /// <param name="filter">Which entries to keep.</param>
    /// <param name="roots">The absolute paths scanned, in order.</param>
    public ScanTreeLoad(Func<IScanFilter, ScanOutcome> scan, IScanFilter filter, IReadOnlyList<string> roots)
    {
        ArgumentNullException.ThrowIfNull(scan);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(roots);
        this.scan = scan;
        this.filter = new ScanProgressFilter(filter, roots);
        RootCount = roots.Count;
    }

    /// <summary>Gets how many roots are scanned.</summary>
    internal int RootCount { get; }

    /// <summary>Gets a value indicating whether the scan leaves out files, which the totals of the tree it goes into have to know.</summary>
    internal bool FiltersFiles => filter.FiltersFiles;

    /// <summary>Gets how far the scan is.</summary>
    internal ScanProgress Progress => filter.Progress;

    /// <summary>Makes the scan end soon with what it has found so far.</summary>
    internal void Stop() => filter.Stop();

    /// <summary>Scans; returns when the scan is over.</summary>
    internal TreeLoadResult Run()
    {
        ScanOutcome outcome = scan(filter);
        return new TreeLoadResult(outcome.Root, outcome.Error);
    }
}
