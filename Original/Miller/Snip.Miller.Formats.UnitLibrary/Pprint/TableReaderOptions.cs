namespace Snip.Miller.Formats.Pprint;

/// <summary>The options that shape how the PPRINT and Markdown readers turn header and data lines into records.</summary>
public sealed record TableReaderOptions
{
    /// <summary>Gets whether fields are named 1, 2, 3... and the first line of each block is data (<c>--implicit-csv-header</c>).</summary>
    public bool ImplicitHeader { get; init; }

    /// <summary>Gets whether a data line may have fewer fields than the header, which leaves the rest empty, or more, which are named by position (<c>--allow-ragged-csv-input</c>).</summary>
    public bool AllowRaggedInput { get; init; }

    /// <summary>Gets the input's name, as the header/data length mismatch error names it.</summary>
    public string FileName { get; init; } = "(stdin)";
}
