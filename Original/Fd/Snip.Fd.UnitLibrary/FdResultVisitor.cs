using Snip.Fd.Filters;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Hands each walked entry that passes fd's filters to <paramref name="reportMatch"/>.</summary>
/// <param name="filter">The filters an entry must pass.</param>
/// <param name="inspector">Describes an entry to the filters.</param>
/// <param name="readsDetails">Whether the filters or the result colours need to know whether an entry is executable or empty.</param>
/// <param name="readsLastWriteTime">Whether the filters need to know when an entry was last modified.</param>
/// <param name="reportMatch">Takes each match and what was read of it: prints it, or keeps it for <c>--exec</c>.</param>
internal sealed class FdResultVisitor(EntryFilter filter, FdEntryInspector inspector, bool readsDetails, bool readsLastWriteTime, Action<WalkEntry, FilterEntry> reportMatch)
    : IWalkVisitor
{
    private readonly bool readsOwner = filter.Owner is not null;

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        FilterEntry described = inspector.Describe(entry, readsDetails, readsLastWriteTime, readsOwner);
        if (filter.IsMatch(described))
        {
            reportMatch(entry, described);
        }

        return WalkAction.Continue;
    }

    /// <summary>Drops the problem: fd shows walk errors only with <c>--show-errors</c>, which Snip has not ported.</summary>
    /// <param name="problem">The problem.</param>
    public void VisitProblem(WalkProblem problem)
    {
    }

    /// <summary>Drops the problem: fd shows ignore file errors only with <c>--show-errors</c>.</summary>
    /// <param name="error">The problem.</param>
    public void VisitIgnoreFileError(IgnoreFileError error)
    {
    }
}
