namespace Snip.Gdu.Tui;

/// <summary>
/// The colours the config file's <c>style:</c> settings change, as written there: a W3C name in lower case or <c>#rrggbb</c>.
/// The defaults are gdu's.
/// </summary>
public sealed record GduTuiColours
{
    /// <summary>Gets the header's text colour (<c>style.header.text-color</c>).</summary>
    public string HeaderText { get; init; } = "#000000";

    /// <summary>Gets the header's background (<c>style.header.background-color</c>).</summary>
    public string HeaderBackground { get; init; } = "#2479D0";

    /// <summary>Gets the footer's text colour (<c>style.footer.text-color</c>).</summary>
    public string FooterText { get; init; } = "#000000";

    /// <summary>Gets the footer's background (<c>style.footer.background-color</c>).</summary>
    public string FooterBackground { get; init; } = "#2479D0";

    /// <summary>Gets the colour of the footer's numbers (<c>style.footer.number-color</c>).</summary>
    public string FooterNumber { get; init; } = "#FFFFFF";

    /// <summary>Gets the selected row's text colour (<c>style.selected-row.text-color</c>), empty for white.</summary>
    public string SelectedRowText { get; init; } = string.Empty;

    /// <summary>Gets the selected row's background (<c>style.selected-row.background-color</c>), empty for green.</summary>
    public string SelectedRowBackground { get; init; } = string.Empty;

    /// <summary>Gets a marked row's text colour (<c>style.marked.text-color</c>), empty for white.</summary>
    public string MarkedRowText { get; init; } = string.Empty;

    /// <summary>Gets a marked row's background (<c>style.marked.background-color</c>), empty for blue.</summary>
    public string MarkedRowBackground { get; init; } = string.Empty;

    /// <summary>Gets the colour of a row's numbers (<c>style.result-row.number-color</c>).</summary>
    public string RowNumber { get; init; } = "#e67100";

    /// <summary>Gets the colour of a directory's name (<c>style.result-row.directory-color</c>).</summary>
    public string DirectoryName { get; init; } = "#3498db";
}
