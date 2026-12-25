namespace Snip.Miller.Records;

/// <summary>
/// The text of a map or an array was asked for that holds an absent value, which JSON has no text for. mlr 6.24.0 ends its whole program
/// there, exit 1, and output not yet written is lost.
/// </summary>
public sealed class MillerAbsentTextException : Exception
{
    /// <summary>mlr's line on standard error, without the line feed.</summary>
    public const string StandardErrorLine = "mlr: internal coding error: absent-values should not have been assigned";

    /// <summary>Initializes a new instance of the <see cref="MillerAbsentTextException"/> class.</summary>
    public MillerAbsentTextException()
        : base(StandardErrorLine)
    {
    }
}
