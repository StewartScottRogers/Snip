namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>PCRE2 10.45's reasons for refusing a pattern that are given in more than one place, as measured with rg 16.0.0.</summary>
internal static class Pcre2Reasons
{
    /// <summary>For parentheses that are not closed.</summary>
    public const string MissingParenthesis = "missing closing parenthesis";

    /// <summary>For a class that is not closed.</summary>
    public const string MissingBracket = "missing terminating ] for character class";

    /// <summary>For a group that is not there.</summary>
    public const string NoSuchGroup = "reference to non-existent subpattern";

    /// <summary>For a group's number that is too large.</summary>
    public const string GroupNumberTooBig = "subpattern number is too big";

    /// <summary>For a group zero groups away.</summary>
    public const string RelativeZero = "a relative value of zero is not allowed";

    /// <summary>For a group's name that is not there.</summary>
    public const string NameExpected = "subpattern name expected";

    /// <summary>For a character past U+10FFFF, or past a byte with <c>--no-unicode</c>.</summary>
    public const string CodePointTooLarge = "character code point value in \\x{} or \\o{} is too large";

    /// <summary>For a pattern PCRE2 cannot hold.</summary>
    public const string TooLarge = "regular expression is too large";

    /// <summary>For a letter that is no option.</summary>
    public const string UnknownOption = "unrecognized character after (? or (?-";

    /// <summary>For a verb that is not known.</summary>
    public const string UnknownVerb = "(*VERB) not recognized or malformed";

    /// <summary>For a name in lowercase after <c>(*</c> that is not known.</summary>
    public const string UnknownAlphaAssertion = "(*alpha_assertion) not recognized";
}
