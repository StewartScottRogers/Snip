using System.Text;

namespace Snip.Globset;

/// <summary>
/// Thrown when a glob cannot be parsed. Its message is Snip's own wording: a port that must print its
/// upstream's text builds it from <see cref="Pattern"/>, <see cref="Error"/> and <see cref="InvalidRange"/>.
/// </summary>
public sealed class GlobSyntaxException : FormatException
{
    internal GlobSyntaxException(string pattern, GlobSyntaxError error, (Rune Start, Rune End)? invalidRange = null)
        : base($"The glob '{pattern}' is not valid: {error}.")
    {
        Pattern = pattern;
        Error = error;
        InvalidRange = invalidRange;
    }

    /// <summary>The glob that could not be parsed.</summary>
    public string Pattern { get; }

    /// <summary>What is wrong with the glob.</summary>
    public GlobSyntaxError Error { get; }

    /// <summary>The first and last character of the range for <see cref="GlobSyntaxError.InvalidRange"/>; otherwise null.</summary>
    public (Rune Start, Rune End)? InvalidRange { get; }
}
