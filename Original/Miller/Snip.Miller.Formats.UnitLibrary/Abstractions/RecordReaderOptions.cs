namespace Snip.Miller.Formats.Abstractions;

/// <summary>The main options that shape how a reader splits its input; a <see langword="null"/> separator takes the format's default.</summary>
public sealed record RecordReaderOptions
{
    /// <summary>Gets the field separator (<c>--ifs</c>), already resolved by <see cref="SeparatorNames.Resolve"/>.</summary>
    public string? FieldSeparator { get; init; }

    /// <summary>Gets the pair separator between a field's name and value (<c>--ips</c>), already resolved.</summary>
    public string? PairSeparator { get; init; }

    /// <summary>Gets the record separator (<c>--irs</c>), already resolved.</summary>
    public string? RecordSeparator { get; init; }

    /// <summary>Gets whether runs of the field separator count as one (<c>--repifs</c>); <see langword="null"/> when not given.</summary>
    public bool? AllowRepeatFieldSeparator { get; init; }

    /// <summary>Gets the field separator regular expression (<c>--ifs-regex</c>), already resolved by <see cref="SeparatorNames.ResolveRegex"/>; it wins over <see cref="FieldSeparator"/>.</summary>
    public string? FieldSeparatorRegex { get; init; }

    /// <summary>Gets the pair separator regular expression (<c>--ips-regex</c>), already resolved; it wins over <see cref="PairSeparator"/>.</summary>
    public string? PairSeparatorRegex { get; init; }

    /// <summary>Gets what happens to comment lines.</summary>
    public CommentHandling Comments { get; init; }

    /// <summary>Gets the prefix that marks a comment line (<c>#</c> unless <c>--pass-comments-with</c> or <c>--skip-comments-with</c> names one).</summary>
    public string CommentPrefix { get; init; } = "#";

    /// <summary>Gets whether a repeated field name gets a <c>_2</c>, <c>_3</c> suffix (Miller's default) rather than overwriting (<c>--no-dedupe-field-names</c>).</summary>
    public bool DedupeFieldNames { get; init; } = true;

    /// <summary>Gets whether a number with a leading zero is octal when inferring types (<c>-O</c>).</summary>
    public bool LeadingZeroIsOctal { get; init; }
}
