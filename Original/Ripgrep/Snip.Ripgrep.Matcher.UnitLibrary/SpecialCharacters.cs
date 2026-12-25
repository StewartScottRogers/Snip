namespace Snip.Ripgrep.Matcher;

/// <summary>Characters in a text that .NET matches otherwise than ripgrep.</summary>
[Flags]
internal enum SpecialCharacters : byte
{
    /// <summary>None of them.</summary>
    None = 0,

    /// <summary>Characters past U+FFFF, each of which is two to .NET.</summary>
    Supplementary = 1,

    /// <summary>Characters of words that .NET takes for none (<see cref="OtherWordCharacters"/>).</summary>
    OtherWord = 2,
}
