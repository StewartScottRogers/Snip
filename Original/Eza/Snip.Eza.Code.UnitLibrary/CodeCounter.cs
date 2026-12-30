using Snip.Eza.Code.Counting;
using Snip.Eza.Code.Rendering;
using Snip.Eza.Code.Walking;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Code;

/// <summary>Counts lines of code for eza's <c>--code</c> table and <c>--loc</c> columns. One instance reads each file once.</summary>
/// <param name="metadata">Reads each entry's metadata.</param>
/// <param name="readEnvironmentVariable">Reads the variables that say where git's own configuration is.</param>
/// <param name="theme">The colours, or <see langword="null"/> when colour is off.</param>
/// <param name="windows">
/// Whether to answer as eza's Windows build does, which groups digits (<c>1,234</c>) and matches <c>.gitignore</c> against
/// absolute paths.
/// </param>
/// <param name="cancellation">The run's cancellation: a cancelled count stops at its next entry or line (ADR-0589).</param>
public sealed class CodeCounter(IEntryMetadataReader metadata, Func<string, string?> readEnvironmentVariable, EzaTheme? theme, bool windows, CancellationToken cancellation = default)
{
    private readonly CodeFileReader files = new(metadata, cancellation);
    private readonly CodeNumbers numbers = new(windows);

    /// <summary>Renders the <c>--code</c> table.</summary>
    /// <param name="paths">The files and directories to count; one given twice counts twice.</param>
    /// <param name="mode">The columns to show.</param>
    /// <returns>The table, or a message of Snip's own (ADR-0275) that there is nothing to count, each line ending in a line feed.</returns>
    public string Table(IReadOnlyList<string> paths, CodeMode mode) =>
        new CodeTable(LanguageTotal.Of(Walk(paths)), theme, numbers).Render(mode);

    /// <summary>Counts the code lines that <c>--loc</c> gives each entry its share of.</summary>
    /// <param name="paths">The listing's directory, or the FILE arguments listed together.</param>
    /// <returns>The number of code lines.</returns>
    public long TotalCode(IReadOnlyList<string> paths) => Walk(paths).Sum(file => file.Lines.Code);

    /// <summary>Renders one entry's <c>--loc</c> cells.</summary>
    /// <param name="path">The entry's path.</param>
    /// <param name="totalCode">The code lines of its listing, from <see cref="TotalCode"/>.</param>
    /// <returns>The cells. An entry that is not counted still names the language its name has, a directory's included.</returns>
    public CodeCells Cells(string path, long totalCode)
    {
        string? language = CodeLanguages.OfPath(path)?.Name;
        long? code = files.Count(path)?.Lines.Code;
        return new CodeCells(
            CodeCell.Paint(language, "da", theme),
            CodeCell.Paint(code is long lines ? numbers.Count(lines) : null, "nb", theme),
            CodeCell.Paint(code is long share ? CodeNumbers.Percent(share, totalCode) : null, "nb", theme));
    }

    private IEnumerable<CountedFile> Walk(IReadOnlyList<string> paths)
    {
        CodeTreeWalker walker = new(metadata, files, readEnvironmentVariable, windows, cancellation);
        return paths.SelectMany(walker.Walk);
    }
}
