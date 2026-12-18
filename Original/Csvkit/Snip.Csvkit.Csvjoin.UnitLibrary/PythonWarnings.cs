namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// CPython 3.14's <c>warnings</c> module as csvjoin meets it: the default action shows a warning the first time
/// its text, category and line are seen (the module's <c>__warningregistry__</c>), as <c>formatwarning</c> words it,
/// on standard error. With <c>-H</c>, csvkit's <c>run</c> (cli.py lines 141-145) ignores agate's
/// <c>Column names not specified</c> warning (every site here is in an <c>agate</c> module, so the filter's <c>module='agate'</c> always matches).
/// </summary>
/// <param name="standardError">Standard error.</param>
/// <param name="ignoreColumnNamesNotSpecified">Whether <c>-H</c>/<c>--no-header-row</c> was given.</param>
internal sealed class PythonWarnings(TextWriter standardError, bool ignoreColumnNamesNotSpecified)
{
    /// <summary>The message start csvkit's filter matches (cli.py line 143).</summary>
    internal const string ColumnNamesNotSpecified = "Column names not specified";

    private readonly HashSet<(PythonWarningSite Site, string Category, string Text)> shown = [];

    /// <summary><c>warnings.warn(text, category)</c> reported at <paramref name="site"/>.</summary>
    /// <param name="site">Where the warning is reported from.</param>
    /// <param name="category">The warning class's <c>__name__</c>.</param>
    /// <param name="text">The message.</param>
    public void Warn(PythonWarningSite site, string category, string text)
    {
        if (ignoreColumnNamesNotSpecified && text.StartsWith(ColumnNamesNotSpecified, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (shown.Add((site, category, text)))
        {
            standardError.Write($"{site.FileName}:{site.LineNumber}: {category}: {text}\n  {site.SourceLine}\n");
        }
    }
}
