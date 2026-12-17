namespace Snip.Miller.Formats.Abstractions;

/// <summary>A writer's separators: the options' where given, else the format's defaults.</summary>
internal sealed record WriterSeparators
{
    /// <summary>Gets the field separator.</summary>
    public required string Field { get; init; }

    /// <summary>Gets the pair separator.</summary>
    public required string Pair { get; init; }

    /// <summary>Gets the record separator.</summary>
    public required string Record { get; init; }

    /// <summary>Fills in the format's defaults.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="defaults">The format's defaults.</param>
    /// <returns>The separators.</returns>
    public static WriterSeparators Resolve(RecordWriterOptions options, FormatSeparatorDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(defaults);
        return new WriterSeparators
        {
            Field = options.FieldSeparator ?? defaults.FieldSeparator,
            Pair = options.PairSeparator ?? defaults.PairSeparator,
            Record = options.RecordSeparator ?? defaults.RecordSeparator,
        };
    }
}
