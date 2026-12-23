using System.Text;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// Stops at a line, field or JSON text that is longer than a .NET string can be, which a small compressed file may hold, before
/// building the string fails in a way that would end the program.
/// </summary>
internal static class RecordTextLimit
{
    /// <summary>The most characters a .NET string holds.</summary>
    public const int LongestText = 0x3FFFFFDF;

    /// <summary>Checks text that is about to grow.</summary>
    /// <param name="text">The text so far.</param>
    /// <param name="added">How many characters are added, at most <paramref name="longestText"/>.</param>
    /// <param name="longestText">The most characters it may hold.</param>
    /// <returns>The text.</returns>
    /// <exception cref="MillerFormatException">They do not fit.</exception>
    public static StringBuilder CheckRoom(StringBuilder text, int added, int longestText) => text.Length <= longestText - added ? text : throw TooLong(longestText);

    /// <summary>Words the error for text that does not fit. mlr has no such limit.</summary>
    /// <param name="longestText">The most characters it may hold.</param>
    /// <returns>The error.</returns>
    public static MillerFormatException TooLong(int longestText) => new($"mlr: the input holds a text of more than {longestText} characters, which is too long.");
}
