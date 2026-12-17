namespace Snip.Fzf.Algorithm;

/// <summary>fzf's character classes, in fzf's order: a class at or below <see cref="Delimiter"/> ends a word.</summary>
internal enum CharClass
{
    /// <summary>White space.</summary>
    White,

    /// <summary>A character that is neither a letter, a digit, white space nor a delimiter.</summary>
    NonWord,

    /// <summary>One of the scheme's delimiter characters.</summary>
    Delimiter,

    /// <summary>A lower-case letter.</summary>
    Lower,

    /// <summary>An upper-case letter.</summary>
    Upper,

    /// <summary>A letter that is neither lower nor upper case.</summary>
    Letter,

    /// <summary>A digit or other number.</summary>
    Number,
}
