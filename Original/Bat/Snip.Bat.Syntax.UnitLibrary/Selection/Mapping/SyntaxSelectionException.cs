namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>Thrown when bat would stop with an error while choosing a syntax. The message is bat's own text, the part
/// after its <c>[bat error]: </c> prefix, and bat exits with status 1.</summary>
public sealed class SyntaxSelectionException : Exception
{
    /// <summary>Creates the exception with bat's message.</summary>
    /// <param name="message">bat's text, without its <c>[bat error]: </c> prefix.</param>
    public SyntaxSelectionException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with bat's message and the error behind it.</summary>
    /// <param name="message">bat's text, without its <c>[bat error]: </c> prefix.</param>
    /// <param name="innerException">The error behind it.</param>
    public SyntaxSelectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>bat's error for a syntax name or extension nothing claims: <c>unknown syntax: 'name'</c>.</summary>
    /// <param name="name">The name as given.</param>
    /// <returns>The exception.</returns>
    public static SyntaxSelectionException UnknownSyntax(string name) => new($"unknown syntax: '{name}'");
}
