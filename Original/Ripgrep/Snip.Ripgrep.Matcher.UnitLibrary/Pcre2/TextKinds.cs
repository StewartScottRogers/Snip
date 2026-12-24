namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What a text holds that needs another .NET expression, because .NET matches UTF-16 code units where PCRE2 matches characters.</summary>
[Flags]
internal enum TextKinds
{
    /// <summary>Only valid characters up to U+FFFF.</summary>
    Basic = 0,

    /// <summary>Characters past U+FFFF, which are two code units each.</summary>
    Supplementary = 1,

    /// <summary>Bytes that are not UTF-8, which no pattern matches (<see cref="SearchedText"/>).</summary>
    Invalid = 2,
}
