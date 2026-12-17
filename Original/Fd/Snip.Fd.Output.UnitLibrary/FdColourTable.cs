namespace Snip.Fd.Output;

/// <summary>
/// The colours fd 10.5.2 gives a directory, a file and an executable, read from <c>LS_COLORS</c>
/// or from fd's own table when <c>LS_COLORS</c> is not set. A file takes the last <c>*suffix</c>
/// entry its name ends with, compared ignoring case unless two entries differ only by case.
/// </summary>
public sealed class FdColourTable
{
    /// <summary>The entries applied before any <c>LS_COLORS</c>: fd colours directories 1;34 when <c>LS_COLORS</c> leaves <c>di</c> out.</summary>
    private const string BuiltInEntries = "di=01;34:ex=01;32";

    private readonly List<KeyValuePair<string, string?>> suffixes = [];
    private readonly HashSet<string> caseSensitiveSuffixes = new(StringComparer.Ordinal);

    private FdColourTable()
    {
    }

    /// <summary>Gets fd's own table, used when <c>LS_COLORS</c> is not set.</summary>
    public static FdColourTable FdDefault { get; } = Parse(FdColourDefaults.LsColors);

    /// <summary>Gets the SGR parameters for a directory (<c>di</c>), or <see langword="null"/> to print it plain.</summary>
    public string? DirectoryStyle { get; private set; }

    /// <summary>Gets the SGR parameters for a file no suffix matches (<c>fi</c>), or <see langword="null"/>.</summary>
    public string? FileStyle { get; private set; }

    /// <summary>Gets the SGR parameters for an executable file (<c>ex</c>), or <see langword="null"/>.</summary>
    public string? ExecutableStyle { get; private set; }

    /// <summary>Chooses the table fd uses for a given <c>LS_COLORS</c> value.</summary>
    /// <param name="lsColors">The <c>LS_COLORS</c> environment variable, or <see langword="null"/> when it is not set.</param>
    /// <returns>fd's own table when <paramref name="lsColors"/> is <see langword="null"/>; otherwise the parsed value.</returns>
    public static FdColourTable FromLsColors(string? lsColors) => lsColors is null ? FdDefault : Parse(lsColors);

    /// <summary>Parses an <c>LS_COLORS</c> value: <c>key=style</c> entries separated by ':'.</summary>
    /// <param name="lsColors">The value to parse.</param>
    /// <returns>The table.</returns>
    public static FdColourTable Parse(string lsColors)
    {
        ArgumentNullException.ThrowIfNull(lsColors);
        FdColourTable table = new();
        foreach (string entry in (BuiltInEntries + ":" + lsColors).Split(':'))
        {
            table.AddEntry(entry);
        }

        table.MarkCaseSensitiveSuffixes();
        return table;
    }

    /// <summary>Gets the SGR parameters for a file that is not a directory.</summary>
    /// <param name="name">The file's name, without its parent.</param>
    /// <param name="isExecutable">Whether the file is executable; <c>ex</c> then wins over any suffix.</param>
    /// <returns>The SGR parameters, or <see langword="null"/> to print the name plain.</returns>
    public string? StyleForFile(string name, bool isExecutable)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (isExecutable && ExecutableStyle is not null)
        {
            return ExecutableStyle;
        }

        for (int index = suffixes.Count - 1; index >= 0; index--)
        {
            string suffix = suffixes[index].Key;
            StringComparison comparison = caseSensitiveSuffixes.Contains(suffix) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            if (name.EndsWith(suffix, comparison))
            {
                return suffixes[index].Value;
            }
        }

        return FileStyle;
    }

    private void AddEntry(string entry)
    {
        int equals = entry.IndexOf('=', StringComparison.Ordinal);
        if (equals < 0)
        {
            return;
        }

        string key = entry[..equals];
        string? style = FdColourStyle.Parse(entry[(equals + 1)..]);
        if (key.StartsWith('*'))
        {
            suffixes.Add(new KeyValuePair<string, string?>(key[1..], style));
            return;
        }

        SetIndicator(key, style);
    }

    private void SetIndicator(string key, string? style)
    {
        switch (key)
        {
            case "di":
                DirectoryStyle = style;
                break;
            case "fi":
                FileStyle = style;
                break;
            case "ex":
                ExecutableStyle = style;
                break;
        }
    }

    private void MarkCaseSensitiveSuffixes()
    {
        IEnumerable<IGrouping<string, string>> groups = suffixes
            .Select(suffix => suffix.Key)
            .Distinct(StringComparer.Ordinal)
            .GroupBy(suffix => suffix, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Skip(1).Any());
        foreach (IGrouping<string, string> group in groups)
        {
            caseSensitiveSuffixes.UnionWith(group);
        }
    }
}
