namespace Snip.Bat.Paging.Content;

/// <summary>
/// When bat strips ANSI escape sequences from the input (<c>--strip-ansi</c>).
/// </summary>
public enum StripAnsiMode
{
    /// <summary>Never strip (bat's default).</summary>
    Never,

    /// <summary>Always strip, when the output is decorated.</summary>
    Always,

    /// <summary>Strip unless the syntax is Plain Text.</summary>
    Auto,
}
