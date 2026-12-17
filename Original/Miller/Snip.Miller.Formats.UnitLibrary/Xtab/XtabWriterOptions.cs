namespace Snip.Miller.Formats.Xtab;

/// <summary>The options that shape the XTAB writer's output beyond its separators.</summary>
public sealed record XtabWriterOptions
{
    /// <summary>Gets whether each record's values are padded on the left with spaces to the widest value's width (<c>--xvright</c>).</summary>
    public bool RightAlignValues { get; init; }
}
