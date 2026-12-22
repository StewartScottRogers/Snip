using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Preview;

/// <summary>
/// Tells when the preview command must run again, as fzf 0.76.0 decides it when it draws the list (<c>focusChanged ||
/// version != t.version</c> in <c>src/terminal.go</c>, MIT): the cursor is on another item, the marks or the items changed, or
/// the query did and the command reads it.
/// </summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfPreviewTrigger(FzfFinderSession session)
{
    private Previewed? previewed;
    private string? previewedQuery;
    private FzfMatchResult seenResults = FzfMatchResult.Empty;

    /// <summary>Tells whether something the command reads changed since this last returned <see langword="true"/>.</summary>
    /// <param name="command">The preview command template.</param>
    /// <returns>Whether to run it again; never before the first results, nor while a tracked reload holds the list.</returns>
    public bool IsPulled(string command)
    {
        FzfSelection selection = session.Selection;
        if (selection.IsTrackBlocked || ReferenceEquals(selection.Results, FzfMatchResult.Empty))
        {
            return false;
        }

        Previewed now = new(selection.Current?.Index, session.Query.MarksVersion, selection.Results.Revision);
        return Changes(now, QueryReadBy(command, selection.Results));
    }

    // A changed query counts once its results are there, so that the command runs once for both.
    private string? QueryReadBy(string command, FzfMatchResult results)
    {
        bool areResultsCurrent = !session.Search.IsPending || !ReferenceEquals(results, seenResults);
        seenResults = results;
        if (!areResultsCurrent)
        {
            return previewedQuery;
        }

        return FzfTemplateSummary.Of(command).ForceUpdate ? session.Query.Query : null;
    }

    private bool Changes(Previewed now, string? query)
    {
        if (now.Equals(previewed) && query == previewedQuery)
        {
            return false;
        }

        previewed = now;
        previewedQuery = query;
        return true;
    }

    private sealed record Previewed(int? Item, long Marks, FzfRevision Revision);
}
