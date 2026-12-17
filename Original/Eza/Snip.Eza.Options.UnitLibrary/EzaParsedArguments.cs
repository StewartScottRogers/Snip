namespace Snip.Eza.Options;

/// <summary>What eza's command line gave so far: the options in the order clap last saw them, their values and the FILE arguments.</summary>
internal sealed class EzaParsedArguments
{
    private readonly List<EzaOptionSpec> _used = [];
    private readonly Dictionary<string, List<string>> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private readonly List<string> _files = [];

    /// <summary>The options given, each where it was last given.</summary>
    public IReadOnlyList<EzaOptionSpec> Used => _used;

    /// <summary>The FILE arguments, in order.</summary>
    public IReadOnlyList<string> Files => _files;

    /// <summary>Records that the option was given, moving it to the end as clap does when an option repeats.</summary>
    /// <param name="spec">The option.</param>
    public void Use(EzaOptionSpec spec)
    {
        _used.Remove(spec);
        _used.Add(spec);
        _counts[spec.Long] = _counts.GetValueOrDefault(spec.Long) + 1;
        _values[spec.Long] = [];
    }

    /// <summary>Adds a value to the option given last; a repeat of the option starts its values again.</summary>
    /// <param name="spec">The option.</param>
    /// <param name="value">The value.</param>
    public void AddValue(EzaOptionSpec spec, string value) => _values[spec.Long].Add(value);

    /// <summary>Adds a FILE argument.</summary>
    /// <param name="file">The argument.</param>
    public void AddFile(string file) => _files.Add(file);

    /// <summary>Whether the option was given.</summary>
    /// <param name="name">The option's long name.</param>
    /// <returns><see langword="true"/> when it was given.</returns>
    public bool IsGiven(string name) => _counts.ContainsKey(name);

    /// <summary>How often the option was given.</summary>
    /// <param name="name">The option's long name.</param>
    /// <returns>The count, 0 when not given.</returns>
    public int CountOf(string name) => _counts.GetValueOrDefault(name);

    /// <summary>The values of the option's last occurrence.</summary>
    /// <param name="name">The option's long name.</param>
    /// <returns>The values; empty when not given or given without one.</returns>
    public IReadOnlyList<string> ValuesOf(string name) => _values.GetValueOrDefault(name, []);

    /// <summary>The option's value: the last occurrence's value, an empty string when given without one, or <see langword="null"/> when not given.</summary>
    /// <param name="name">The option's long name.</param>
    /// <returns>The value.</returns>
    public string? ValueOf(string name) => IsGiven(name) ? ValuesOf(name).LastOrDefault() ?? "" : null;

    /// <summary>The usage line clap prints after <c>Usage: </c>, naming the given options except those left out.</summary>
    /// <param name="programName">The program name.</param>
    /// <param name="leftOut">Options not to name.</param>
    /// <param name="added">An option to name after the given ones when it is not among them.</param>
    /// <returns>The usage line.</returns>
    public string UsageLine(string programName, IEnumerable<EzaOptionSpec> leftOut, EzaOptionSpec? added)
    {
        List<EzaOptionSpec> shown = [.. _used.Except(leftOut)];
        if (added is not null && !shown.Contains(added))
        {
            shown.Add(added);
        }

        string files = _files.Count > 0 ? "<FILE>..." : "[FILE]...";
        return string.Join(' ', [programName, .. shown.Select(spec => spec.Display), files]);
    }
}
