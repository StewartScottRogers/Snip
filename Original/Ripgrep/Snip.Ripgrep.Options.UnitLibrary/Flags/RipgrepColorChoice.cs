namespace Snip.Ripgrep.Options.Flags;

/// <summary>The value of <c>--color</c>.</summary>
public enum RipgrepColorChoice
{
    /// <summary><c>never</c>: no colour.</summary>
    Never,

    /// <summary><c>auto</c>, the default: colour when writing to a terminal.</summary>
    Auto,

    /// <summary><c>always</c>: colour always.</summary>
    Always,

    /// <summary><c>ansi</c>: colour always, with ANSI escapes even on Windows.</summary>
    Ansi,
}
