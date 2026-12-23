namespace Snip.Miller.Formats.Abstractions;

/// <summary>The separators a writer puts between fields, names and values, and records, and the style of the names and values; a <see langword="null"/> separator takes the format's default.</summary>
public sealed record RecordWriterOptions
{
    /// <summary>Gets the field separator (<c>--ofs</c>), already resolved by <see cref="SeparatorNames.Resolve"/>.</summary>
    public string? FieldSeparator { get; init; }

    /// <summary>Gets the pair separator (<c>--ops</c>), already resolved.</summary>
    public string? PairSeparator { get; init; }

    /// <summary>Gets the record separator (<c>--ors</c>), already resolved.</summary>
    public string? RecordSeparator { get; init; }

    /// <summary>Gets what each field name and value is passed through just before it is written.</summary>
    public FieldTextStyle FieldText { get; init; } = FieldTextStyle.Unchanged;
}
