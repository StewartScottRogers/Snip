namespace Snip.Ripgrep.Options.Flags;

/// <summary>A flag that prints something and exits, taking priority over every other mode.</summary>
public enum RipgrepSpecialMode
{
    /// <summary>No special mode was asked for.</summary>
    None,

    /// <summary><c>-h</c>: the short help.</summary>
    ShortHelp,

    /// <summary><c>--help</c>: the long help.</summary>
    LongHelp,

    /// <summary><c>-V</c>: the version line.</summary>
    ShortVersion,

    /// <summary><c>--version</c>: the version line and the features.</summary>
    LongVersion,

    /// <summary><c>--pcre2-version</c>: the PCRE2 version.</summary>
    Pcre2Version,
}
