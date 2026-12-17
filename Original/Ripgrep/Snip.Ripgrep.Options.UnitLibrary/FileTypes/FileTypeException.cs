namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>
/// A file type error ripgrep reports and exits 2 for: a bad <c>--type-add</c> definition, an unrecognized
/// <c>-t</c> or <c>-T</c> type, or a selected type's glob that does not parse. <see cref="Exception.Message"/> is
/// rg's text after its <c>rg: </c> prefix.
/// </summary>
public sealed class FileTypeException : Exception
{
    /// <summary>Creates the error with rg's message text.</summary>
    /// <param name="message">rg's message, without the <c>rg: </c> prefix.</param>
    public FileTypeException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the error with rg's message text and the error that caused it.</summary>
    /// <param name="message">rg's message, without the <c>rg: </c> prefix.</param>
    /// <param name="innerException">The error that caused this one.</param>
    public FileTypeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Creates the error with rg's message for a definition that is not <c>type:glob</c> or <c>type:include:types</c>.</summary>
    public FileTypeException()
        : base(InvalidDefinitionMessage)
    {
    }

    /// <summary>rg's message for a <c>--type-add</c> definition it cannot use.</summary>
    public const string InvalidDefinitionMessage = "invalid definition (format is type:glob, e.g., html:*.html)";

    /// <summary>rg's message for a <c>-t</c> or <c>-T</c> type no definition names.</summary>
    /// <param name="name">The type name given.</param>
    /// <returns>The message.</returns>
    public static string UnrecognizedFileTypeMessage(string name) => $"unrecognized file type: {name}";
}
