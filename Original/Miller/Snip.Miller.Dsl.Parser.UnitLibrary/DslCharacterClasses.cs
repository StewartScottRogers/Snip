namespace Snip.Miller.Dsl.Parser;

/// <summary>The character classes of Miller's DSL lexer (pkg/parsing/mlr.bnf at 6.24.0).</summary>
internal static class DslCharacterClasses
{
    private const string BracedPunctuation = " !#$%&'\\()*+,-./:;<=>?@[]^_`|~";

    /// <summary>Whether <paramref name="character"/> is a letter: ASCII letters and everything from U+00A0 up.</summary>
    public static bool IsLetter(char character)
    {
        return char.IsAsciiLetter(character) || character >= '\u00a0';
    }

    /// <summary>Whether <paramref name="character"/> may start a name: a letter or an underscore.</summary>
    public static bool IsLeadingNameCharacter(char character)
    {
        return IsLetter(character) || character == '_';
    }

    /// <summary>Whether <paramref name="character"/> may continue a name: a letter, a digit or an underscore.</summary>
    public static bool IsNameCharacter(char character)
    {
        return IsLeadingNameCharacter(character) || char.IsAsciiDigit(character);
    }

    /// <summary>Whether <paramref name="character"/> may stand unescaped inside <c>${...}</c> or <c>@{...}</c>.</summary>
    public static bool IsBracedNameCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character >= '\u00a0' || BracedPunctuation.Contains(character);
    }

    /// <summary>Whether <paramref name="character"/> may stand unescaped inside a string literal.</summary>
    public static bool IsStringCharacter(char character)
    {
        return character >= ' ' && character != '"' && character != '\\';
    }

    /// <summary>Whether <paramref name="character"/> is whitespace the lexer skips.</summary>
    public static bool IsWhitespace(char character)
    {
        return character is ' ' or '\t' or '\n' or '\r';
    }
}
