namespace Snip.Gdu.Tui.Actions.Filtering;

/// <summary>The filters' input lines of one run of the UI, opened as a page by the first filter key.</summary>
internal sealed class FilterState
{
    private FilterInputLines? lines;

    /// <summary>The input lines.</summary>
    /// <param name="session">The UI.</param>
    public FilterInputLines LinesOf(TuiSession session)
    {
        if (lines is null)
        {
            lines = new FilterInputLines(session.Browser, session.Options.UseColours, () => session.TableHasFocus);
            session.OpenPage(lines);
        }

        return lines;
    }
}
