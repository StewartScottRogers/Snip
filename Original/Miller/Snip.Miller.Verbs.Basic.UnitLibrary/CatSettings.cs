namespace Snip.Miller.Verbs.Basic;

/// <summary>What <c>cat</c>'s flags asked for.</summary>
internal sealed class CatSettings
{
    /// <summary>Gets or sets the counter field's name; empty for no counter.</summary>
    public string CounterFieldName { get; set; } = string.Empty;

    /// <summary>Gets or sets the first record to number.</summary>
    public long CounterStart { get; set; } = 1;

    /// <summary>Gets or sets the numbering step.</summary>
    public long CounterStep { get; set; } = 1;

    /// <summary>Gets or sets the fields counters are grouped by, or <see langword="null"/> for one counter.</summary>
    public IReadOnlyList<string>? GroupByFieldNames { get; set; }

    /// <summary>Gets or sets a value indicating whether to prepend <c>filename</c>.</summary>
    public bool DoFileName { get; set; }

    /// <summary>Gets or sets a value indicating whether to prepend <c>filenum</c>.</summary>
    public bool DoFileNumber { get; set; }
}
