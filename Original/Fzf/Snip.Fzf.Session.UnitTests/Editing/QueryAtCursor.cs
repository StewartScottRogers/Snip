namespace Snip.Fzf.Session.Editing;

/// <summary>
/// Writes a query with its cursor as one string, the bar marking the cursor ("ab|c"), as the measurements read it: fzf
/// 0.76.0 was given the query with <c>--query</c>, the keys, then "|" and Enter bound to <c>print-query</c>.
/// </summary>
internal static class QueryAtCursor
{
    public static FzfQueryEditor Parse(string queryWithCursor, char? wordSeparator = null)
    {
        int cursor = queryWithCursor.IndexOf('|', StringComparison.Ordinal);
        FzfQueryEditor editor = new(queryWithCursor.Remove(cursor, 1), wordSeparator);
        editor.MoveCursorTo(editor.Text[..cursor].EnumerateRunes().Count());
        return editor;
    }

    public static string Show(FzfQueryEditor editor) => editor.TextBeforeCursor + "|" + editor.TextAfterCursor;
}
