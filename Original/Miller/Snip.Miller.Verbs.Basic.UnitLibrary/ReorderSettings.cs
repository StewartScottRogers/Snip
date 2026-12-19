namespace Snip.Miller.Verbs.Basic;

/// <summary>What <c>reorder</c>'s flags asked for.</summary>
internal sealed class ReorderSettings
{
    /// <summary>Gets or sets the names or regexes given with <c>-f</c> or <c>-r</c>.</summary>
    public IReadOnlyList<string>? FieldNames { get; set; }

    /// <summary>Gets or sets a value indicating whether the names are regexes (<c>-r</c>).</summary>
    public bool Regexes { get; set; }

    /// <summary>Gets or sets a value indicating whether fields go at the end or after the center field.</summary>
    public bool PutAfter { get; set; }

    /// <summary>Gets or sets the field to put them before or after, empty for the start or end of the record.</summary>
    public string CenterFieldName { get; set; } = string.Empty;
}
