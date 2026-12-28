namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The classes that <c>(?a)</c> and its letters hold to ASCII.</summary>
[Flags]
internal enum Pcre2AsciiClasses
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary><c>aD</c>: <c>\d</c>.</summary>
    Digits = 1,

    /// <summary><c>aS</c>: <c>\s</c>.</summary>
    Space = 2,

    /// <summary><c>aW</c>: <c>\w</c>, and with it <c>\b</c>.</summary>
    Word = 4,

    /// <summary><c>aP</c>: the POSIX classes such as <c>[:alpha:]</c>.</summary>
    Posix = 8,

    /// <summary><c>aT</c>, and <c>aP</c> too: <c>[:digit:]</c> and <c>[:xdigit:]</c>.</summary>
    PosixDigits = 16,

    /// <summary><c>a</c>: all of them.</summary>
    All = Digits | Space | Word | Posix | PosixDigits,
}

/// <summary>The settings that change how PCRE2 reads what follows them, such as <c>(?i)</c>.</summary>
/// <param name="IgnoresCase"><c>i</c>.</param>
/// <param name="IsMultiline"><c>m</c>: whether <c>^</c> and <c>$</c> match at every line.</param>
/// <param name="IsDotAll"><c>s</c>: whether <c>.</c> matches what ends a line.</param>
/// <param name="IsExtended"><c>x</c>: whether white space and comments are left out.</param>
/// <param name="IsExtendedInClass"><c>xx</c>: whether spaces and tabs in a class are left out too.</param>
/// <param name="CapturesNamedOnly"><c>n</c>: whether plain parentheses capture nothing.</param>
/// <param name="IsUngreedy"><c>U</c>: whether quantifiers are lazy unless a <c>?</c> follows.</param>
/// <param name="IsUnicode">Whether the text is Unicode; false with <c>--no-unicode</c>. No setting in a pattern changes it.</param>
/// <param name="EndsLinesWithCarriageReturn">Whether a carriage return ends a line too, with <c>--crlf</c>. No setting in a pattern changes it.</param>
internal readonly record struct Pcre2Flags(
    bool IgnoresCase,
    bool IsMultiline,
    bool IsDotAll,
    bool IsExtended,
    bool IsExtendedInClass,
    bool CapturesNamedOnly,
    bool IsUngreedy,
    bool IsUnicode,
    bool EndsLinesWithCarriageReturn)
{
    /// <summary><c>a</c>: the classes held to ASCII. <c>(?^)</c> leaves them.</summary>
    public Pcre2AsciiClasses AsciiClasses { get; init; }

    /// <summary><c>r</c>: whether, ignoring case, a letter of ASCII and one outside it are never the same.</summary>
    public bool IsCaselessRestricted { get; init; }

    /// <summary><c>J</c>: whether two groups can have one name. <c>(?^)</c> leaves it.</summary>
    public bool AllowsDuplicateNames { get; init; }

    /// <summary>Whether a class that <c>(?a)</c> can hold to ASCII holds more than ASCII's characters.</summary>
    /// <param name="named">The class, as <c>(?a)</c> counts it.</param>
    public bool IsUnicodeClass(Pcre2AsciiClasses named) => IsUnicode && (AsciiClasses & named) == 0;

    /// <summary>The settings after <c>(?^)</c>.</summary>
    public Pcre2Flags Reset() => this with
    {
        IgnoresCase = false,
        IsMultiline = false,
        IsDotAll = false,
        IsExtended = false,
        IsExtendedInClass = false,
        CapturesNamedOnly = false,
        IsCaselessRestricted = false,
    };

    /// <summary>The settings after one letter; null when PCRE2 has no such letter.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="isOn">Whether it is turned on.</param>
    public Pcre2Flags? With(char letter, bool isOn) => letter switch
    {
        'i' => this with { IgnoresCase = isOn },
        'm' => this with { IsMultiline = isOn },
        's' => this with { IsDotAll = isOn },
        'r' => this with { IsCaselessRestricted = isOn },
        _ => WithSyntax(letter, isOn),
    };

    /// <summary>The settings after a letter that changes how a pattern is written.</summary>
    private Pcre2Flags? WithSyntax(char letter, bool isOn) => letter switch
    {
        'x' => this with { IsExtended = isOn, IsExtendedInClass = false },
        'n' => this with { CapturesNamedOnly = isOn },
        'U' => this with { IsUngreedy = isOn },
        'J' => this with { AllowsDuplicateNames = isOn },
        _ => null,
    };
}
