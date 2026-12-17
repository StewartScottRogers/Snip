namespace Snip.Bat.Paging.Content;

/// <summary>
/// Decides whether a decorated print strips ANSI escape sequences, as bat 0.27.0's InteractivePrinter does.
/// </summary>
public static class StripAnsiResolver
{
    /// <summary>
    /// Resolves <paramref name="mode"/> for one input.
    /// </summary>
    /// <param name="mode">The <c>--strip-ansi</c> mode.</param>
    /// <param name="showNonprintable">Whether <c>--show-all</c> is on; it turns stripping off.</param>
    /// <param name="isPlainTextSyntax">Whether the input's syntax is Plain Text.</param>
    /// <returns><see langword="true"/> when the escape sequences are stripped.</returns>
    public static bool Resolve(StripAnsiMode mode, bool showNonprintable, bool isPlainTextSyntax)
    {
        return !showNonprintable && (mode == StripAnsiMode.Always || (mode == StripAnsiMode.Auto && !isPlainTextSyntax));
    }
}
