namespace Snip.Miller.Formats.Markdown;

/// <summary>The options that shape the Markdown writer's output.</summary>
public sealed record MarkdownWriterOptions
{
    /// <summary>Gets whether each block's cells are padded to its column's width (<c>--omd-aligned</c>), which holds each block until it ends, rather than written as each record arrives.</summary>
    public bool Aligned { get; init; }

    /// <summary>Gets whether numeric columns get the <c>---:</c> right-alignment marker (<c>--right-align-numeric</c>).</summary>
    public bool RightAlignNumeric { get; init; }
}
