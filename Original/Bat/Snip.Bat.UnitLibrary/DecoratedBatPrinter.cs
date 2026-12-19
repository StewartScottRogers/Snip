using System.Text;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat;

/// <summary>bat's <c>InteractivePrinter</c> without colour: each line prepared as bat prepares it (<c>-A</c>,
/// binary content, <c>--sanitize</c>, <c>--strip-ansi</c>), squeezed by <c>-s</c> over the lines in range, its tabs
/// expanded, and laid out by <see cref="StylePrinter"/> with the header, snip and footer around it.</summary>
internal sealed class DecoratedBatPrinter : IBatPrinter
{
    private readonly BatSettings settings;
    private readonly ContentType? contentType;
    private readonly bool stripAnsi;
    private readonly StylePrinter style;
    private readonly TextWriter output;
    private readonly BlankLineSqueezer? squeezer;

    /// <summary>Creates the printer for one input.</summary>
    /// <param name="settings">The run's settings.</param>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="stripAnsi">Whether escape sequences are stripped from each line.</param>
    /// <param name="style">The decorations for the input.</param>
    /// <param name="output">Standard output.</param>
    public DecoratedBatPrinter(BatSettings settings, ContentType? contentType, bool stripAnsi, StylePrinter style, TextWriter output)
    {
        this.settings = settings;
        this.contentType = contentType;
        this.stripAnsi = stripAnsi;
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
        int number = (int)line.Number;
        string? text = DecoratedLineContent.Prepare(line.Line, number, contentType, settings.Content, stripAnsi);
        if (text is null || line.IsOutOfRange)
        {
            return;
        }

        bool empty = text.TrimEnd('\r', '\n').Length == 0;
        if (IsSqueezed(empty))
        {
            return;
        }

        int cursor = 0;
        string expanded = TabExpander.Expand(text, settings.Content.TabWidth, ref cursor);
        WriteLine(settings.NumberNonblank && empty ? null : number, expanded);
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

    // With no component and no wrapping bat writes the line as it is, without adding a missing line feed.
    private void WriteLine(int? number, string text)
    {
        if (settings.Components == StyleComponent.None && settings.Wrapping == WrappingMode.Never)
        {
            output.Write(text);
            return;
        }

        style.WriteLine(number, text);
    }

    private bool IsQuietlyEmpty() => contentType is null && settings.QuietEmpty;

    /// <summary>The settings <see cref="StylePrinter"/> lays an input out with: binary content shown as text counts as
    /// shown by <c>-A</c>, which frames it and prints its lines as bat does under <c>--binary=as-text</c>.</summary>
    /// <param name="settings">The run's settings.</param>
    /// <returns>The style settings.</returns>
    public static StyleSettings StyleSettingsFor(BatSettings settings) => new(
        settings.Components,
        settings.TerminalWidth,
        settings.Wrapping,
        settings.Content.ShowNonprintable || settings.Content.Binary == BinaryBehavior.AsText);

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
