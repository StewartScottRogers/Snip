using Snip.Fzf.Options;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Compares <see cref="FzfAdvancedListPainter"/> with the screens fzf 0.76.0 drew, cell by cell: grapheme, width and style.
/// </summary>
/// <remarks>
/// Measured on 2026-12-21 with the pinned fzf 0.76.0 (96b2a980, linux_amd64) in WSL on a pseudo-terminal of 10 rows by 40
/// columns, without keys: <c>(sleep 2) | script -q -e -c "stty rows 10 cols 40 -onlcr; env -i TERM=xterm-256color
/// FZF_DEFAULT_OPTS= timeout --foreground -s KILL 1 ./fzf --sync [OPTIONS] &lt; in.txt" /dev/null</c>. fzf is killed so
/// that its last frame stays; replaying the bytes through <c>AnsiScreen</c> leaves that frame. The list has all rows but two, at the
/// top in the default layout and below the two rows of the input in the reverse one.
/// </remarks>
internal static class AdvancedListMeasured
{
    private const int DefaultScreenRows = 10;
    private const int ScreenColumns = 40;
    private const int InputRows = 2;
    private const string Query = "zebra";

    /// <summary>Results from texts, each with the first <c>zebra</c> in it as its match.</summary>
    public static FzfAdvancedListItem[] Matched(params string[] texts) =>
        [.. texts.Select(text => new FzfAdvancedListItem(new FzfListItem(text) { MatchPositions = PositionsIn(text) }))];

    /// <summary>Results from texts under an empty query.</summary>
    public static FzfAdvancedListItem[] Unqueried(params string[] texts) => [.. texts.Select(text => new FzfAdvancedListItem(new FzfListItem(text)))];

    /// <summary>Results from texts with colour codes, as <c>--ansi</c> reads them, under an empty query.</summary>
    public static FzfAdvancedListItem[] Colored(params string[] texts) => [.. texts.Select(text => new FzfAdvancedListItem(FzfListItem.FromAnsi(text)))];

    /// <summary>Results from texts with colour codes, each with the first <c>zebra</c> in it as its match.</summary>
    public static FzfAdvancedListItem[] ColoredMatched(params string[] texts) =>
        [.. Colored(texts).Select(result => result with { Item = result.Item with { MatchPositions = PositionsIn(result.Item.Text) } })];

    /// <summary>The first <c>zebra</c> of <paramref name="text"/>, in runes.</summary>
    public static int[] PositionsIn(string text)
    {
        int start = text[..text.IndexOf(Query, StringComparison.Ordinal)].EnumerateRunes().Count();
        return [.. Enumerable.Range(start, Query.Length)];
    }

    /// <summary>The result, selected.</summary>
    public static FzfAdvancedListItem Selected(FzfAdvancedListItem item) => item with { Item = item.Item with { IsSelected = true } };

    /// <summary>The result with its fields cut after each colon.</summary>
    public static FzfAdvancedListItem WithColonFields(FzfAdvancedListItem item)
    {
        List<FzfItemField> fields = [];
        int start = 0;
        string[] parts = item.Item.Text.Split(':');
        for (int index = 0; index < parts.Length; index++)
        {
            int delimiter = index < parts.Length - 1 ? 1 : 0;
            int end = start + parts[index].EnumerateRunes().Count() + delimiter;
            fields.Add(new FzfItemField(new FzfRuneRange(start, end), delimiter));
            start = end;
        }

        return item with { Fields = fields };
    }

    /// <summary>The view from <paramref name="scrollOffset"/> on, with the scroll bar's numbers as the finder works them out.</summary>
    public static FzfAdvancedListView ViewOf(FzfAdvancedListItem[] results, int current, int scrollOffset, FzfListArea area, FzfAdvancedListSettings settings)
    {
        int wrapColumns = FzfItemLineCounter.WrapColumns(area.Columns, settings.Scrollbar.Length, settings);
        return new FzfAdvancedListView([.. results.Skip(scrollOffset)], current - scrollOffset)
        {
            TotalResults = results.Length,
            ScrollOffset = scrollOffset,
            AverageLines = FzfItemLineCounter.Average(index => results[index].Item.Text, results.Length, scrollOffset, area.Rows, wrapColumns, settings),
        };
    }

    /// <summary>The settings and the styles fzf's options give on a 256-colour terminal.</summary>
    public static (FzfAdvancedListSettings Settings, FzfStyles Styles) Of(params string[] arguments)
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf(arguments);
        return (FzfAdvancedListSettings.From(options, _ => null), FzfStyles.From(options, _ => null, TerminalColourDepth.Extended256));
    }

    /// <summary>Asserts that the painter draws the list of <paramref name="capture"/>.</summary>
    /// <param name="capture">The bytes fzf wrote.</param>
    /// <param name="results">Every result, in list order.</param>
    /// <param name="current">The index of the result the cursor is on.</param>
    /// <param name="arguments">fzf's options that change how the list looks.</param>
    /// <param name="scrollOffset">The index of the first visible result.</param>
    /// <param name="columns">The list's columns.</param>
    /// <param name="adjust">Changes the view before it is drawn.</param>
    /// <param name="screenRows">The rows of the screen.</param>
    public static void AssertMatches(
        ReadOnlySpan<byte> capture,
        FzfAdvancedListItem[] results,
        int current,
        string[] arguments,
        int scrollOffset = 0,
        int columns = ScreenColumns,
        Func<FzfAdvancedListView, FzfAdvancedListView>? adjust = null,
        int screenRows = DefaultScreenRows)
    {
        AnsiScreen screen = new(new TerminalSize(ScreenColumns, screenRows));
        screen.Write(capture);
        ScreenFrame measured = screen.AlternateFrame;
        (FzfAdvancedListSettings settings, FzfStyles styles) = Of(arguments);
        FzfListArea area = new(arguments.Contains("--layout=reverse") ? InputRows : 0, 0, screenRows - InputRows, columns);
        FzfAdvancedListView view = ViewOf(results, current, scrollOffset, area, settings);
        ScreenFrame painted = new(new TerminalSize(ScreenColumns, screenRows));

        new FzfAdvancedListPainter(settings, styles).Paint(painted, area, adjust?.Invoke(view) ?? view);

        for (int row = area.Top; row < area.Top + area.Rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Assert.AreEqual(measured[row, column], painted[row, column], $"row {row} column {column}\nfzf:\n{measured}\nsnip:\n{painted}");
            }
        }
    }
}
