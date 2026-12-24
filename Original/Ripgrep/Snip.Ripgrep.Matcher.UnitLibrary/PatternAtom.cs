using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>One part of an expression that matches a single character, or an anchor.</summary>
/// <param name="Text">How it is written.</param>
/// <param name="IsAnchor">Whether it is the start or end of a line or of the text.</param>
/// <param name="IsWholeTextAnchor">Whether it is the start or end of the text alone: <c>\A</c>, <c>\z</c>, or <c>^</c> and <c>$</c> under <c>(?-m)</c>.</param>
/// <param name="IsDotAll">Whether <c>.</c> matches a line feed where it stands.</param>
internal readonly record struct PatternAtom(string Text, bool IsAnchor, bool IsWholeTextAnchor, bool IsDotAll)
{
    /// <summary>Whether it matches one of the characters of a text.</summary>
    /// <param name="characters">The characters.</param>
    public bool MatchesOneOf(string characters)
    {
        if (IsAnchor)
        {
            return false;
        }

        // A match of no character is an assertion such as \B.
        return Text.Length == 1 && Text != "."
            ? characters.Contains(Text, StringComparison.Ordinal)
            : Regex.Matches(characters, Text, RegexOptions.CultureInvariant | (IsDotAll ? RegexOptions.Singleline : RegexOptions.None)).Any(match => match.Length > 0);
    }
}
