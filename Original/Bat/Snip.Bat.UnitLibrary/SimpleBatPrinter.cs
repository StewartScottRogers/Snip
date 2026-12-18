using System.Text;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat;

/// <summary>bat's <c>SimplePrinter</c>: no header, no footer, no snip; each line in range written as it is read
/// (or drawn by <c>-A</c>, or sanitized), blank runs squeezed by <c>-s</c> over every line read, those out of range included.</summary>
/// <param name="settings">The run's settings.</param>
/// <param name="contentType">The input's content type.</param>
/// <param name="output">Standard output.</param>
internal sealed class SimpleBatPrinter(BatSettings settings, ContentType? contentType, TextWriter output) : IBatPrinter
{
    private readonly BlankLineSqueezer? squeezer = BlankLineSqueezer.ForOptions(settings.SqueezeLimit is not null, settings.SqueezeLimit);

    /// <inheritdoc/>
    public void PrintHeader(bool isFirstInput)
    {
    }

    /// <inheritdoc/>
    public void PrintSnip()
    {
    }

    /// <inheritdoc/>
    public void PrintLine(WalkedLine<byte[]> line)
    {
        if ((squeezer is not null && !squeezer.Admit(line.Line)) || line.IsOutOfRange)
        {
            return;
        }

        output.Write(Encoding.UTF8.GetString(PlainLineRenderer.Render(line.Line, (int)line.Number, contentType, settings.Content)));
    }

    /// <inheritdoc/>
    public void PrintFooter()
    {
    }
}
