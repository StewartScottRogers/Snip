namespace Snip.Bat.Options;

/// <summary>When bat does something: the values of --color, --decorations, --paging, --strip-ansi and --sanitize.</summary>
public enum BatWhen
{
    /// <summary>Decide from whether the output is a terminal (the default).</summary>
    Auto,
    /// <summary>Never.</summary>
    Never,
    /// <summary>Always.</summary>
    Always,
}
