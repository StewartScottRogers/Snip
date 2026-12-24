namespace Snip.Ripgrep.Matcher.Pcre2;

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
    /// <summary>The settings after <c>(?^)</c>.</summary>
    public Pcre2Flags Reset() => this with
    {
        IgnoresCase = false,
        IsMultiline = false,
        IsDotAll = false,
        IsExtended = false,
        IsExtendedInClass = false,
        CapturesNamedOnly = false,
    };

    /// <summary>The settings after one letter; null when PCRE2 has no such letter, or it needs more than a changed setting.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="isOn">Whether it is turned on.</param>
    public Pcre2Flags? With(char letter, bool isOn) => letter switch
    {
        'i' => this with { IgnoresCase = isOn },
        'm' => this with { IsMultiline = isOn },
        's' => this with { IsDotAll = isOn },
        _ => WithSyntax(letter, isOn),
    };

    /// <summary>The settings after a letter that changes how a pattern is written.</summary>
    private Pcre2Flags? WithSyntax(char letter, bool isOn) => letter switch
    {
        'x' => this with { IsExtended = isOn, IsExtendedInClass = false },
        'n' => this with { CapturesNamedOnly = isOn },
        'U' => this with { IsUngreedy = isOn },
        _ => null,
    };
}
