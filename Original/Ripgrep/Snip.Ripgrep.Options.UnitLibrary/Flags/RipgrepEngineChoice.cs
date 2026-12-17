namespace Snip.Ripgrep.Options.Flags;

/// <summary>The regex engine, set by <c>--engine</c>, <c>-P</c> and <c>--auto-hybrid-regex</c>.</summary>
public enum RipgrepEngineChoice
{
    /// <summary><c>default</c>: ripgrep's own regex engine.</summary>
    Default,

    /// <summary><c>pcre2</c>: PCRE2, as <c>-P/--pcre2</c> asks.</summary>
    Pcre2,

    /// <summary><c>auto</c>: the default engine, or PCRE2 when the pattern needs it.</summary>
    Auto,
}
