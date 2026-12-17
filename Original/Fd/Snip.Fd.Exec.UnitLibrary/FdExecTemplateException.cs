namespace Snip.Fd.Exec;

/// <summary>
/// An <c>--exec-batch</c> command fd refuses as a usage error (exit 2). The message is fd's
/// own text, without its <c>error: </c> prefix and usage lines.
/// </summary>
public sealed class FdExecTemplateException : Exception
{
    /// <summary>Creates the exception with fd's message.</summary>
    public FdExecTemplateException()
    {
    }

    /// <summary>Creates the exception with fd's message.</summary>
    /// <param name="message">fd's error text.</param>
    public FdExecTemplateException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with fd's message and the exception behind it.</summary>
    /// <param name="message">fd's error text.</param>
    /// <param name="innerException">The exception behind it.</param>
    public FdExecTemplateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
