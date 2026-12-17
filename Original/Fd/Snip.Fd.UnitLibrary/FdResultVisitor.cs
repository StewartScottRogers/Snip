using Snip.Fd.Filters;
using Snip.Fd.Output;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Prints each walked entry that passes fd's filters.</summary>
/// <param name="filter">The filters an entry must pass.</param>
/// <param name="formatter">Turns a match into the text fd prints.</param>
/// <param name="inspector">Describes an entry to the filters.</param>
/// <param name="readsDetails">Whether the filters need to know whether an entry is executable or empty.</param>
/// <param name="readsLastWriteTime">Whether the filters need to know when an entry was last modified.</param>
/// <param name="output">Where matches are printed.</param>
internal sealed class FdResultVisitor(EntryFilter filter, FdResultFormatter formatter, FdEntryInspector inspector, bool readsDetails, bool readsLastWriteTime, TextWriter output)
    : IWalkVisitor
{
    private readonly bool readsOwner = filter.Owner is not null;

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        if (filter.IsMatch(inspector.Describe(entry, readsDetails, readsLastWriteTime, readsOwner)))
        {
            output.Write(formatter.FormatResult(entry.Path, entry.IsDirectory));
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
