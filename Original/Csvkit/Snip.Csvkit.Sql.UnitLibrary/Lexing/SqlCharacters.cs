namespace Snip.Csvkit.Sql.Lexing;

/// <summary>The character classes SQLite's tokenizer uses.</summary>
internal static class SqlCharacters
{
    /// <summary>
    /// True for the white space between tokens: space, tab, line feed, form feed and carriage return. A vertical tab is
    /// not white space to SQLite (observed, 3.50.4: <c>select\v1</c> is <c>unrecognized token: "\v"</c>).
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it separates tokens.</returns>
    internal static bool IsSpace(char character) => character is ' ' or '\t' or '\n' or '\f' or '\r';

    /// <summary>True for a character that can start a bare name: an ASCII letter, an underscore or any non-ASCII character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether a bare name can start with it.</returns>
    internal static bool IsIdentifierStart(char character) => char.IsAsciiLetter(character) || character == '_' || character >= '\u0080';

    /// <summary>True for a character that can continue a bare name: a start character, an ASCII digit or a dollar sign.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether a bare name can continue with it.</returns>
    internal static bool IsIdentifierPart(char character) => IsIdentifierStart(character) || char.IsAsciiDigit(character) || character == '$';

    /// <summary>The character at <paramref name="index"/>, or <c>'\0'</c> past the end of the text.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="index">The index.</param>
    /// <returns>The character, or <c>'\0'</c>.</returns>
    internal static char At(string sql, int index) => index < sql.Length ? sql[index] : '\0';

    /// <summary>The first index at or after <paramref name="index"/> whose character does not match <paramref name="predicate"/>.</summary>
    /// <param name="sql">The SQL text.</param>
    /// <param name="index">Where to start.</param>
    /// <param name="predicate">The characters to skip.</param>
    /// <returns>The index of the first character not skipped, or the text's length.</returns>
    internal static int SkipWhile(string sql, int index, Func<char, bool> predicate)
    {
        int position = index;
        while (position < sql.Length && predicate(sql[position]))
        {
            position++;
        }

        return position;
    }
}
