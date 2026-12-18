namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// Python's default handling of the warnings agate raises (<c>warnings.showwarning</c> under the <c>default</c>
/// action): each distinct warning at a location is written once to standard error as
/// <c>&lt;file&gt;:&lt;line&gt;: &lt;Category&gt;: &lt;message&gt;</c> and the stripped source line below it. The file is
/// agate's module path inside <c>site-packages</c> (ADR-0127), and csvkit's <c>run</c> ignores
/// <c>Column names not specified</c> under <c>-H</c> (<c>csvkit/cli.py</c> lines 141-143).
/// </summary>
/// <param name="standardError">Standard error.</param>
/// <param name="ignoreColumnNamesNotSpecified">Whether <c>-H</c>/<c>--no-header-row</c> was given.</param>
internal sealed class AgateWarnings(TextWriter standardError, bool ignoreColumnNamesNotSpecified)
{
    private const string ColumnNamesNotSpecified = "Column names not specified";
    private readonly HashSet<string> shown = new(StringComparer.Ordinal);

    /// <summary>Writes one warning, unless it was shown before at the same location or is filtered out.</summary>
    /// <param name="location">Where Python reports the warning (the caller agate's <c>stacklevel=2</c> names).</param>
    /// <param name="category">The warning's class name, such as <c>RuntimeWarning</c>.</param>
    /// <param name="message">The warning's text.</param>
    public void Warn(AgateWarningLocation location, string category, string message)
    {
        if (ignoreColumnNamesNotSpecified && message.StartsWith(ColumnNamesNotSpecified, StringComparison.Ordinal))
        {
            return;
        }

        string text = $"{location.File}:{location.Line}: {category}: {message}\n  {location.Source}\n";
        if (shown.Add(text))
        {
            standardError.Write(text);
        }
    }
}
