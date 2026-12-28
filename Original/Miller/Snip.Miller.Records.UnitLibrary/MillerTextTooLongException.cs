namespace Snip.Miller.Records;

/// <summary>
/// A text made from values is longer than a .NET string can be: the indented JSON of a map or an array nested from about
/// 23,000 levels, or a text that joins several long ones. mlr 6.24.0 has no such limit, but does not finish a text of a
/// deeply nested value in any useful time (ADR-0265).
/// </summary>
public sealed class MillerTextTooLongException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerTextTooLongException"/> class for one value's JSON text.</summary>
    /// <param name="length">How many characters the text would have.</param>
    public MillerTextTooLongException(long length)
        : base($"mlr: a deeply nested value's JSON text would be {length} characters, which is too long.")
    {
    }

    private MillerTextTooLongException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception for a text that joins the texts of several values.</summary>
    /// <param name="length">How many characters the text would have.</param>
    /// <returns>The exception.</returns>
    public static MillerTextTooLongException OfJoinedText(long length) =>
        new($"mlr: a text joined from several values would be {length} characters, which is too long.");
}
