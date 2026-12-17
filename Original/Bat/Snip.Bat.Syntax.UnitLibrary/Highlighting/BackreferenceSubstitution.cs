using System.Text;
using System.Text.RegularExpressions;
using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Replaces a pattern's back-references with the escaped text of the captures they name, as syntect's <c>regex_with_refs</c>.</summary>
internal static class BackreferenceSubstitution
{
    private const string MetaCharacters = @"\.+*?()|[]{}^$#&-~";

    /// <summary>Returns <paramref name="source"/> with each <c>\N</c> replaced by capture N of <paramref name="captures"/>, escaped; a capture that did not take part leaves nothing.</summary>
    /// <param name="source">The pattern in Oniguruma syntax.</param>
    /// <param name="captures">The match whose captures fill the back-references.</param>
    /// <returns>The substituted pattern.</returns>
    public static SyntaxRegex Substitute(string source, Match captures)
    {
        StringBuilder output = new(source.Length);
        bool lastWasEscape = false;
        foreach (char character in source)
        {
            AppendCharacter(output, character, lastWasEscape, captures);
            lastWasEscape = character == '\\' && !lastWasEscape;
        }

        return new SyntaxRegex(output.ToString());
    }

    private static void AppendCharacter(StringBuilder output, char character, bool lastWasEscape, Match captures)
    {
        if (lastWasEscape && char.IsAsciiDigit(character))
        {
            AppendEscaped(output, captures.Groups[character - '0']);
        }
        else if (lastWasEscape)
        {
            output.Append('\\').Append(character);
        }
        else if (character != '\\')
        {
            output.Append(character);
        }
    }

    private static void AppendEscaped(StringBuilder output, Group group)
    {
        foreach (char character in group.Success ? group.Value : string.Empty)
        {
            output.Append(MetaCharacters.Contains(character, StringComparison.Ordinal) ? "\\" : string.Empty).Append(character);
        }
    }
}
