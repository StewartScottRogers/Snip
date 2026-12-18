namespace Snip.Csvkit.Agatesql.Naming;

/// <summary>
/// How csvsql 2.2.0 names each input's table (<c>csvkit/utilities/csvsql.py</c> lines 109-110 and 179-188): the next
/// name of <c>--tables</c>, split on commas, while any is left; then <c>stdin</c> for standard input; then the file's
/// base name without its extension (<c>os.path.splitext(os.path.basename(f.name))[0]</c>).
/// </summary>
public sealed class CsvsqlTableNames
{
    private readonly Queue<string> remaining;
    private readonly bool windowsPaths;

    /// <summary>Creates the names for one run.</summary>
    /// <param name="tablesOption">The <c>--tables</c> value, or <see langword="null"/> when absent; an empty value names nothing (line 109).</param>
    /// <param name="windowsPaths">Whether paths are read as <c>ntpath</c> reads them (CPython on Windows) rather than <c>posixpath</c>.</param>
    public CsvsqlTableNames(string? tablesOption, bool windowsPaths)
    {
        remaining = new Queue<string>(string.IsNullOrEmpty(tablesOption) ? [] : tablesOption.Split(','));
        this.windowsPaths = windowsPaths;
    }

    /// <summary>Creates the names for one run, reading paths as CPython does on this operating system.</summary>
    /// <param name="tablesOption">The <c>--tables</c> value, or <see langword="null"/>.</param>
    /// <returns>The names.</returns>
    public static CsvsqlTableNames ForThisPlatform(string? tablesOption) => new(tablesOption, OperatingSystem.IsWindows());

    /// <summary>
    /// Ports lines 180-188: <c>self.table_names.pop(0)</c>, or on <c>IndexError</c> <c>stdin</c> for <c>-</c> or an
    /// empty path (which csvkit opens as <c>sys.stdin</c>), else the file's stem.
    /// </summary>
    /// <param name="path">The input path as given.</param>
    /// <returns>The table name.</returns>
    public string Next(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (remaining.TryDequeue(out string? name))
        {
            return name;
        }

        return path is "" or "-" ? "stdin" : SplitExtension(BaseName(path));
    }

    /// <summary>
    /// <c>os.path.basename</c>: what follows the last <c>/</c>; with <c>ntpath</c>, also the last <c>\</c>, after a
    /// drive's <c>X:</c>.
    /// </summary>
    private string BaseName(string path)
    {
        if (!windowsPaths)
        {
            return path[(path.LastIndexOf('/') + 1)..];
        }

        string rest = path.Length >= 2 && path[1] == ':' ? path[2..] : path;
        return rest[(rest.LastIndexOfAny(['/', '\\']) + 1)..];
    }

    /// <summary>
    /// <c>genericpath._splitext</c> on a base name: the text before the last dot, unless every character before that
    /// dot is a dot too (a leading-dot name such as <c>.csv</c> has no extension).
    /// </summary>
    private static string SplitExtension(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot > 0 && name.AsSpan(0, dot).ContainsAnyExcept('.') ? name[..dot] : name;
    }
}
