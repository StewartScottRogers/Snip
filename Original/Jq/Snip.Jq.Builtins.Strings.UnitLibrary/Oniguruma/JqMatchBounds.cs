using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Refuses a match .NET cannot have found: where its engine loses count of its captures, a match or a group can begin
/// before the search or end after the text (ADR-0449).
/// </summary>
internal static class JqMatchBounds
{
    /// <summary>Checks a match.</summary>
    /// <param name="match">The match, or the failure to find one.</param>
    /// <param name="start">Where the search started.</param>
    /// <param name="length">The length of the text searched.</param>
    /// <returns>The match.</returns>
    /// <exception cref="Evaluator.Engine.JqError">The match or one of its groups is not in the text.</exception>
    public static Match Check(Match match, int start, int length)
    {
        return !match.Success || (match.Index >= start && match.Groups.Values.All(group => IsWithin(group.Index, group.Length, length)))
            ? match
            : throw JqRegexFailure.OfMatching();
    }

    /// <summary>Gets whether a piece of text lies in a text.</summary>
    /// <param name="index">Where it begins.</param>
    /// <param name="pieceLength">Its length.</param>
    /// <param name="length">The length of the text.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsWithin(int index, int pieceLength, int length) => index >= 0 && pieceLength >= 0 && index + pieceLength <= length;
}
