namespace Snip.Fd.Output;

/// <summary>Wraps text in the ANSI escape bytes fd 10.5.2 prints around a coloured segment.</summary>
public static class FdColourText
{
    /// <summary>Paints <paramref name="text"/> as <c>ESC[style m text ESC[0m</c>, or returns it unchanged when the style is plain.</summary>
    /// <param name="style">The SGR parameters, or <see langword="null"/> for plain text.</param>
    /// <param name="text">The text to paint.</param>
    /// <returns>The painted text.</returns>
    public static string Paint(string? style, string text) =>
        style is null ? text : "\u001b[" + style + "m" + text + "\u001b[0m";
}
