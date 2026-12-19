namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// CPython 3.14's <c>warnings</c> module as the csvkit tools meet agate's warnings: the default action shows a
/// warning the first time its text, category and site are seen (the module's <c>__warningregistry__</c>), as
/// <c>formatwarning</c> words it (<c>Lib/_py_warnings.py</c>, <c>_formatwarnmsg_impl</c>), on standard error. With
/// <c>-H</c>, csvkit's <c>run</c> (cli.py lines 141-145) ignores agate's <c>Column names not specified</c> warning;
/// <c>filterwarnings</c> matches the message's start without regard to case.
/// </summary>
/// <param name="standardError">Standard error.</param>
/// <param name="ignoreColumnNamesNotSpecified">Whether <c>-H</c>/<c>--no-header-row</c> was given.</param>
public sealed class AgateWarnings(TextWriter standardError, bool ignoreColumnNamesNotSpecified)
{
    /// <summary>The message start csvkit's filter matches (cli.py line 143).</summary>
    public const string ColumnNamesNotSpecified = "Column names not specified";

    private readonly HashSet<(AgateWarningSite Site, string Category, string Message)> shown = [];

    /// <summary><c>warnings.warn(message, category)</c> reported at <paramref name="site"/>.</summary>
    /// <param name="site">Where the warning is reported from.</param>
    /// <param name="category">The warning class's <c>__name__</c>, such as <c>RuntimeWarning</c>.</param>
    /// <param name="message">The message.</param>
    public void Warn(AgateWarningSite site, string category, string message)
    {
        ArgumentNullException.ThrowIfNull(site);
        ArgumentNullException.ThrowIfNull(message);
        if (ignoreColumnNamesNotSpecified && message.StartsWith(ColumnNamesNotSpecified, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (shown.Add((site, category, message)))
        {
            standardError.Write($"{site.File}:{site.Line}: {category}: {message}\n  {site.Source}\n");
        }
    }
}
