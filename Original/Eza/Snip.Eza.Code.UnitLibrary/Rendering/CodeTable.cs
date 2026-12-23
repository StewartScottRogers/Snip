using System.Text;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Code.Rendering;

/// <summary>
/// eza 0.23.5's <c>--code</c> table, measured from the pinned binary: a header, one row per language, a rule as wide as
/// the widest row and a total. The width is the same whatever the terminal's.
/// </summary>
/// <remarks>
/// Every line but the rule starts with a space, and columns stand two spaces apart; a row's end is not padded. Colours:
/// the header is <c>hd</c>, a language <c>da</c>, its files, code and share <c>nb</c>, its other counts and the rule
/// <c>xx</c>, its bar <c>di</c>, and the total bold whatever the theme.
/// </remarks>
/// <param name="languages">The languages, in order.</param>
/// <param name="theme">The theme, or <see langword="null"/> when colour is off.</param>
/// <param name="numbers">Writes the numbers.</param>
internal sealed class CodeTable(IReadOnlyList<LanguageTotal> languages, EzaTheme? theme, CodeNumbers numbers)
{
    private const string NothingFound = "Nothing to count: no file --code could read is in a language it knows. In a directory it skips names that start with . and what git ignores.";
    private const string Separator = "  ";
    private static readonly AnsiStyle Bold = new(AnsiAttributes.Bold);

    private readonly LanguageTotal total = LanguageTotal.Sum("Total", languages);

    /// <summary>Renders the table.</summary>
    /// <param name="mode">The columns to show.</param>
    /// <returns>The table, or the message that there is nothing to show, each line ending in a line feed.</returns>
    public string Render(CodeMode mode)
    {
        if (languages.Count == 0)
        {
            return Style("xx").Paint(NothingFound) + "\n";
        }

        Column[] columns = [.. Columns().Where(column => column.Mode is null || mode == CodeMode.Both || column.Mode == mode)];
        int[] widths = [.. columns.Select(column => languages.Append(total).Select(row => column.Text(row).Length).Append(column.Header.Length).Max())];
        StringBuilder text = new();
        AppendRow(text, columns, widths, column => (column.Header, Style("hd")));
        foreach (LanguageTotal language in languages)
        {
            AppendRow(text, columns, widths, column => (column.Text(language), Style(column.Key)));
        }

        text.Append(Style("xx").Paint(new string('─', 1 + widths.Sum() + (Separator.Length * (widths.Length - 1))))).Append('\n');
        AppendRow(text, columns, widths, column => (column.Text(total), theme is null ? AnsiStyle.Plain : Bold));
        return text.ToString();
    }

    private static void AppendRow(StringBuilder text, Column[] columns, int[] widths, Func<Column, (string Text, AnsiStyle Style)> cellOf)
    {
        StringBuilder row = new(" ");
        for (int index = 0; index < columns.Length; index++)
        {
            (string cell, AnsiStyle style) = cellOf(columns[index]);
            string padding = new(' ', widths[index] - cell.Length);
            string painted = cell.Length == 0 ? cell : style.Paint(cell);
            row.Append(index == 0 ? painted + padding : Separator + (columns[index].IsBar ? painted : padding + painted));
        }

        text.Append(row.ToString().TrimEnd(' ')).Append('\n');
    }

    private Column[] Columns()
    {
        long mostCode = languages[0].Lines.Code;
        return
        [
            new Column("Language", "da", null, row => row.Name),
            new Column("Files", "nb", null, row => numbers.Count(row.Files)),
            new Column("Lines", "xx", CodeMode.Lines, row => numbers.Count(row.Lines.Lines)),
            new Column("Code", "nb", CodeMode.Lines, row => numbers.Count(row.Lines.Code)),
            new Column("Comments", "xx", CodeMode.Lines, row => numbers.Count(row.Lines.Comments)),
            new Column("Blanks", "xx", CodeMode.Lines, row => numbers.Count(row.Lines.Blanks)),
            new Column("Code %", "nb", CodeMode.Percent, row => CodeNumbers.Percent(row.Lines.Code, total.Lines.Code) ?? "-"),
            new Column(string.Empty, "di", CodeMode.Percent, row => ReferenceEquals(row, total) ? string.Empty : ShareBar.Draw(row.Lines.Code, mostCode)) { IsBar = true },
        ];
    }

    private AnsiStyle Style(string key) => theme?[key] ?? AnsiStyle.Plain;

    // Mode is the mode that shows the column beside both; null for a column every mode shows.
    private sealed record Column(string Header, string Key, CodeMode? Mode, Func<LanguageTotal, string> Text)
    {
        public bool IsBar { get; init; }
    }
}
