namespace Snip.Miller.Records;

/// <summary>
/// A map or an array nests so deeply that its indented JSON text is longer than a .NET string can be, from about 23,000
/// levels. mlr 6.24.0 has no such limit, but does not finish such a text in any useful time (ADR-0265).
/// </summary>
public sealed class MillerTextTooLongException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerTextTooLongException"/> class.</summary>
    /// <param name="length">How many characters the text would have.</param>
    public MillerTextTooLongException(long length)
        : base($"mlr: a deeply nested value's JSON text would be {length} characters, which is too long.")
    {
    }
}
