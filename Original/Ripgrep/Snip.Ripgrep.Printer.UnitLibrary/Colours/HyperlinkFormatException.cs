namespace Snip.Ripgrep.Printer.Colours;

/// <summary>A <c>--hyperlink-format</c> value rg 16.0.0 refuses; the message is rg's, as it follows <c>error parsing flag --hyperlink-format: </c>.</summary>
public sealed class HyperlinkFormatException : FormatException
{
    /// <summary>Creates the exception with rg's message.</summary>
    /// <param name="message">rg's message for the refused value.</param>
    public HyperlinkFormatException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with no message.</summary>
    public HyperlinkFormatException()
    {
    }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    /// <param name="message">rg's message for the refused value.</param>
    /// <param name="innerException">The exception that caused it.</param>
    public HyperlinkFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
