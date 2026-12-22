using System.Text;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat;

/// <summary>bat's <c>InteractivePrinter</c>: each line prepared as bat prepares it (<c>-A</c>, binary content,
/// <c>--sanitize</c>, <c>--strip-ansi</c>), highlighted by <see cref="LineHighlighter"/>, squeezed by <c>-s</c> over the lines
/// in range, painted by <see cref="LinePainter"/>, and laid out by <see cref="StylePrinter"/> with the header, snip and
/// footer around it.</summary>
internal sealed class DecoratedBatPrinter : IBatPrinter
{
    private readonly BatSettings settings;
    private readonly LinePreparation preparation;
    private readonly LineHighlighter? highlighter;
    private readonly LinePainter painter;
    private readonly StylePrinter style;
    private readonly TextWriter output;
    private readonly BlankLineSqueezer? squeezer;

    /// <summary>Creates the printer for one input.</summary>
    /// <param name="settings">The run's settings.</param>
    /// <param name="preparation">What is done to each line first.</param>
    /// <param name="highlighter">The input's highlighter, or <see langword="null"/> without colour.</param>
    /// <param name="painter">Paints each line.</param>
    /// <param name="style">The decorations for the input.</param>
    /// <param name="output">Standard output.</param>
    public DecoratedBatPrinter(BatSettings settings, LinePreparation preparation, LineHighlighter? highlighter, LinePainter painter, StylePrinter style, TextWriter output)
    {
        this.settings = settings;
        this.preparation = preparation;
        this.highlighter = highlighter;
        this.painter = painter;
        this.style = style;
        this.output = output;
        squeezer = BlankLineSqueezer.ForOptions(settings.SqueezeLimit is not null, settings.SqueezeLimit);
    }

    /// <summary>Tells what bat's header calls an input's content.</summary>
    /// <param name="contentType">The input's content type.</param>
    /// <returns>The content kind.</returns>
    public static ContentKind KindOf(ContentType? contentType) => contentType switch
    {
        null => ContentKind.Empty,
        ContentType.Binary => ContentKind.Binary,
        ContentType.Utf16LittleEndian => ContentKind.Utf16LittleEndian,
        ContentType.Utf16BigEndian => ContentKind.Utf16BigEndian,
        _ => ContentKind.Text,
    };

    /// <inheritdoc/>
    public void PrintHeader(bool isFirstInput)
    {
        if (!IsQuietlyEmpty())
        {
            style.WriteHeader(isFirstInput);
        }
    }

    /// <inheritdoc/>
    public void PrintSnip() => style.WriteSnip();

    /// <inheritdoc/>
    public void PrintLine(WalkedLine<byte[]> line)
    {
        string? text = DecoratedLineContent.Prepare(line.Line, (int)line.Number, preparation.ContentType, settings.Content, preparation.StripAnsi, preparation.StripOverstrike);
        if (text is null)
        {
            return;
        }

        IReadOnlyList<StyledRegion> regions = highlighter?.Highlight(text) ?? [new StyledRegion(text, default)];
        bool empty = text.TrimEnd('\r', '\n').Length == 0;
        if (!line.IsOutOfRange && !IsSqueezed(empty))
        {
            WriteLine(line, regions, empty);
        }
    }

    private void WriteLine(WalkedLine<byte[]> line, IReadOnlyList<StyledRegion> regions, bool empty)
    {
        bool marked = settings.Coloured && settings.HighlightedLines.IsHighlighted(line.Number, line.MaxBuffered);
        style.WriteLine(settings.NumberNonblank && empty ? null : (int)line.Number, painter.Paint(regions, marked));
        output.Write(painter.AfterLine(marked));
    }

    // -s counts the empty lines in a row that are in range.
    private bool IsSqueezed(bool empty) => squeezer is not null && !squeezer.Admit(empty ? ReadOnlySpan<byte>.Empty : "x"u8);

    /// <inheritdoc/>
    public void PrintFooter()
    {
        if (!IsQuietlyEmpty())
        {
            style.WriteFooter();
        }
    }

    private bool IsQuietlyEmpty() => preparation.ContentType is null && settings.QuietEmpty;

    /// <summary>Decodes text as UTF-8 for the syntax selector's first line, or <see langword="null"/> when it is not valid UTF-8.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The text, or <see langword="null"/>.</returns>
    public static string? DecodeStrictly(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }
}
