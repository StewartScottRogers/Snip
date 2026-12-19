namespace Snip.Miller.Verbs.Basic;

/// <summary>What <c>uniq</c>'s flags asked for.</summary>
internal sealed class UniqSettings
{
    /// <summary>Gets or sets the names given with <c>-g</c>, <c>-f</c> or <c>-x</c>.</summary>
    public IReadOnlyList<string>? FieldNames { get; set; }

    /// <summary>Gets or sets a value indicating whether the names are the fields to leave out (<c>-x</c>).</summary>
    public bool InvertFieldNames { get; set; }

    /// <summary>Gets or sets a value indicating whether to show counts (<c>-c</c>).</summary>
    public bool ShowCounts { get; set; }

    /// <summary>Gets or sets a value indicating whether to show only the number of distinct values (<c>-n</c>).</summary>
    public bool ShowDistinctCountOnly { get; set; }

    /// <summary>Gets or sets the count field's name (<c>-o</c>).</summary>
    public string OutputFieldName { get; set; } = "count";

    /// <summary>Gets or sets a value indicating whether whole records are compared (<c>-a</c>).</summary>
    public bool WholeRecords { get; set; }
}
