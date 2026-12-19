using System.Text;
using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>
/// Writes the printer's output to its stream, as rg 16.0.0's colour-aware writer does: text is counted for <c>--stats</c>' bytes
/// printed, while colour and hyperlink escape sequences are written only when colour is on and are never counted.
/// </summary>
/// <param name="stream">The stream written to.</param>
/// <param name="colour">Whether colour (and with it hyperlinks) is on.</param>
internal sealed class PrinterOutput(Stream stream, bool colour)
{
    /// <summary>Gets the number of bytes of text written so far, escape sequences left out.</summary>
    public long BytesWritten { get; private set; }

    /// <summary>Writes bytes.</summary>
    /// <param name="bytes">The bytes to write.</param>
    public void Write(ReadOnlySpan<byte> bytes)
    {
        stream.Write(bytes);
        BytesWritten += bytes.Length;
    }

    /// <summary>Writes one byte.</summary>
    /// <param name="value">The byte to write.</param>
    public void Write(byte value) => Write([value]);

    /// <summary>Writes text as UTF-8.</summary>
    /// <param name="text">The text to write.</param>
    public void Write(string text) => Write(Encoding.UTF8.GetBytes(text));

    /// <summary>Switches to a colour spec: its set sequence, which starts with a reset, when colour is on.</summary>
    /// <param name="spec">The spec.</param>
    public void SetColour(ColourSpec spec) => WriteEscape(Encoding.ASCII.GetBytes(spec.SetSequence()));

    /// <summary>Resets every colour and style, when colour is on.</summary>
    public void ResetColour() => WriteEscape("\e[0m"u8);

    /// <summary>Writes text in a spec, then a reset: rg's <c>write_spec</c>, which writes both sequences even for an empty spec.</summary>
    /// <param name="spec">The spec.</param>
    /// <param name="text">The text.</param>
    public void WriteColoured(ColourSpec spec, ReadOnlySpan<byte> text)
    {
        SetColour(spec);
        Write(text);
        ResetColour();
    }

    /// <summary>Opens a hyperlink when colour is on and there is a URL.</summary>
    /// <param name="url">The hyperlink's URL, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when a hyperlink was opened, so <see cref="EndHyperlink"/> must close it.</returns>
    public bool StartHyperlink(byte[]? url)
    {
        if (!colour || url is null)
        {
            return false;
        }

        HyperlinkOutput.WriteStart(stream, url);
        return true;
    }

    /// <summary>Closes the hyperlink <see cref="StartHyperlink"/> opened, if it opened one.</summary>
    /// <param name="opened">What <see cref="StartHyperlink"/> returned.</param>
    public void EndHyperlink(bool opened)
    {
        if (opened)
        {
            stream.Write(HyperlinkOutput.End);
        }
    }

    private void WriteEscape(ReadOnlySpan<byte> sequence)
    {
        if (colour)
        {
            stream.Write(sequence);
        }
    }
}
