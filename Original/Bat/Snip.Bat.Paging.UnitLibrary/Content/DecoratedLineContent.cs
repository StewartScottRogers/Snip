namespace Snip.Bat.Paging.Content;

/// <summary>
/// Prepares one line's text as bat 0.27.0's InteractivePrinter does before highlighting it, when decorations or
/// colour are on: <c>--show-all</c> drawing; otherwise nothing for binary content unless <c>--binary=as-text</c>,
/// then the decoded line, sanitized or else stripped of escape sequences. Tabs are expanded afterwards by
/// <see cref="TabExpander"/>.
/// </summary>
public static class DecoratedLineContent
{
    /// <summary>
    /// Prepares one line.
    /// </summary>
    /// <param name="line">The line's bytes, line ending included.</param>
    /// <param name="lineNumber">The line's 1-based number.</param>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="options">The content options.</param>
    /// <param name="stripAnsi">Whether escape sequences are stripped (<see cref="StripAnsiResolver.Resolve"/>).</param>
    /// <param name="stripOverstrike">Whether overstriking is removed first, as for the Manpage and Command Help syntaxes.</param>
    /// <returns>The line's text, or <see langword="null"/> when the line is not printed.</returns>
    public static string? Prepare(ReadOnlySpan<byte> line, int lineNumber, ContentType? contentType, ContentOptions options, bool stripAnsi, bool stripOverstrike)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.ShowNonprintable)
        {
            return NonprintableRenderer.Render(line, options.TabWidth, options.Notation);
        }

        if (!PrintsContent(contentType, options.Binary))
        {
            return null;
        }

        string decoded = LineDecoder.Decode(contentType, lineNumber, line);
        decoded = stripOverstrike ? OverstrikeStripper.Strip(decoded) : decoded;
        if (options.Sanitize)
        {
            return ContentSanitizer.Sanitize(decoded);
        }

        return stripAnsi ? AnsiStripper.Strip(decoded) : decoded;
    }

    /// <summary>
    /// Whether a decorated print shows an input's lines; bat 0.27.0 hides binary and empty inputs unless
    /// <c>--binary=as-text</c> (or <c>--show-all</c>) is given.
    /// </summary>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="binary">The <c>--binary</c> behaviour.</param>
    /// <returns><see langword="true"/> when the lines are printed.</returns>
    public static bool PrintsContent(ContentType? contentType, BinaryBehavior binary)
    {
        return binary == BinaryBehavior.AsText || contentType is not (null or ContentType.Binary);
    }
}
