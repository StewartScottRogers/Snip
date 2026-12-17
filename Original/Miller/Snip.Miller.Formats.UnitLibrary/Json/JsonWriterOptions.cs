namespace Snip.Miller.Formats.Json;

/// <summary>The options that shape the JSON writer's output.</summary>
public sealed record JsonWriterOptions
{
    /// <summary>Gets whether each record spans lines with one field per line (<c>--jvstack</c>, the default) rather than sitting on one line (<c>--no-jvstack</c>).</summary>
    public bool VerticalStack { get; init; } = true;

    /// <summary>Gets whether the records are wrapped in <c>[</c> and <c>]</c> and joined by commas (<c>--jlistwrap</c>, the default) rather than written one after another (<c>--no-jlistwrap</c>).</summary>
    public bool ListWrap { get; init; } = true;

    /// <summary>Gets whether every scalar is written as a quoted string, numbers and booleans included (<c>--jvquoteall</c>).</summary>
    public bool QuoteAll { get; init; }
}
