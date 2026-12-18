namespace Snip.Gdu.Report.Text.Colour;

/// <summary>Paints text in the bold colours gdu's terminal listing uses (fatih/color's <c>Sprint</c> with a foreground colour and bold): each text between its colour's start escape and <c>ESC[0;22m</c>, or the text alone when colour escapes are off.</summary>
public sealed class BoldColourText
{
    private const string Reset = "\u001b[0;22m";

    private readonly bool _writesEscapes;

    private BoldColourText(bool writesEscapes) => _writesEscapes = writesEscapes;

    /// <summary>Gets the colours as gdu prints them to a terminal: bold yellow <c>ESC[33;1m</c>, bold red <c>ESC[31;1m</c> and bold blue <c>ESC[34;1m</c>, each ended by <c>ESC[0;22m</c>.</summary>
    public static BoldColourText Escaped { get; } = new(writesEscapes: true);

    /// <summary>Gets no colour at all: what gdu prints to a terminal when <c>NO_COLOR</c> is set or <c>TERM</c> is <c>dumb</c>, which keeps the terminal listing's wide columns but writes no escape.</summary>
    public static BoldColourText Plain { get; } = new(writesEscapes: false);

    /// <summary>Paints a size's number in bold yellow (gdu's <c>orange</c>).</summary>
    /// <param name="text">The text to paint.</param>
    /// <returns>The painted text.</returns>
    public string Orange(string text) => Paint("\u001b[33;1m", text);

    /// <summary>Paints an item count's number in bold red.</summary>
    /// <param name="text">The text to paint.</param>
    /// <returns>The painted text.</returns>
    public string Red(string text) => Paint("\u001b[31;1m", text);

    /// <summary>Paints a directory's name or path in bold blue.</summary>
    /// <param name="text">The text to paint.</param>
    /// <returns>The painted text.</returns>
    public string Blue(string text) => Paint("\u001b[34;1m", text);

    /// <summary>Paints a symbolic link's name in bold cyan <c>ESC[36;1m</c>, as <c>--show-symlink-target</c> shows it.</summary>
    /// <param name="text">The text to paint.</param>
    /// <returns>The painted text.</returns>
    public string Cyan(string text) => Paint("\u001b[36;1m", text);

    private string Paint(string colourStart, string text) => _writesEscapes ? colourStart + text + Reset : text;
}
