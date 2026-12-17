namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The OSC 8 escape sequences rg 16.0.0 writes around hyperlinked output.</summary>
public static class HyperlinkOutput
{
    /// <summary>The sequence that ends a hyperlink: <c>ESC ] 8 ; ; ESC \</c>.</summary>
    public static ReadOnlySpan<byte> End => "\e]8;;\e\\"u8;

    /// <summary>Writes the sequence that starts a hyperlink to <paramref name="url"/>: <c>ESC ] 8 ; ; url ESC \</c>.</summary>
    /// <param name="output">The stream to write to.</param>
    /// <param name="url">The hyperlink's URL.</param>
    public static void WriteStart(Stream output, ReadOnlySpan<byte> url)
    {
        output.Write("\e]8;;"u8);
        output.Write(url);
        output.Write("\e\\"u8);
    }
}
