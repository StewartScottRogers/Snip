using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Produces the bytes bat 0.27.0 writes for one line when output is undecorated and uncoloured (its
/// SimplePrinter): <c>--show-all</c> drawing, else <c>--sanitize</c>, else the line's bytes as they are, binary
/// content and tabs included.
/// </summary>
public static class PlainLineRenderer
{
    /// <summary>
    /// Renders one line.
    /// </summary>
    /// <param name="line">The line's bytes, line ending included.</param>
    /// <param name="lineNumber">The line's 1-based number.</param>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="options">The content options.</param>
    /// <returns>The bytes to write.</returns>
    public static byte[] Render(ReadOnlySpan<byte> line, int lineNumber, ContentType? contentType, ContentOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.ShowNonprintable)
        {
            return Encoding.UTF8.GetBytes(NonprintableRenderer.Render(line, options.TabWidth, options.Notation));
        }

        if (options.Sanitize)
        {
            return Encoding.UTF8.GetBytes(ContentSanitizer.Sanitize(LineDecoder.Decode(contentType, lineNumber, line)));
        }

        return line.ToArray();
    }
}
