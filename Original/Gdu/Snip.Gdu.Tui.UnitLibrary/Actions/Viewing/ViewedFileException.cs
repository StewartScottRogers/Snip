namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>A failure to read a viewed file. Its message is what gdu shows after <c>Error reading file: </c>.</summary>
/// <param name="message">The message.</param>
internal sealed class ViewedFileException(string message) : IOException(message)
{
    /// <summary>A file that ends too early, in Go's words.</summary>
    public static ViewedFileException UnexpectedEnd() => new("unexpected EOF");
}
