using System.Text;
using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>What the standard and summary printers need to hyperlink a path: the <c>--hyperlink-format</c>, the system's values and how a printed path becomes absolute.</summary>
/// <param name="format">The parsed <c>--hyperlink-format</c>; an empty format writes no hyperlinks.</param>
/// <param name="host">The <c>{host}</c> value, from <see cref="HyperlinkEnvironment.Host"/>.</param>
/// <param name="wslPrefix">The <c>{wslprefix}</c> value, from <see cref="HyperlinkEnvironment.WslPrefix"/>.</param>
/// <param name="absolutePath">Turns a printed path into the absolute path the hyperlink points at, or <see langword="null"/> when there is none (no hyperlink is written); <see cref="HyperlinkTarget.Resolve"/> is rg's.</param>
/// <param name="isWindows">Whether the process runs on Windows, which decides how <c>{path}</c> is encoded.</param>
public sealed class PrinterHyperlinks(HyperlinkFormat format, string host, string wslPrefix, Func<string, string?> absolutePath, bool isWindows)
{
    private string? lastPath;

    private byte[]? lastEncodedPath;

    /// <summary>
    /// Gets a value indicating whether the format holds <c>{line}</c>. Under <c>--heading</c> rg hyperlinks each line's prelude
    /// only when it does; otherwise the heading's hyperlink is the only one.
    /// </summary>
    public bool IsLineDependent => format.Parts.Any(part => part.Variable == HyperlinkVariable.Line);

    /// <summary>The URL of the hyperlink for a printed path.</summary>
    /// <param name="path">The path as the printer was given it.</param>
    /// <param name="line">The line number, or <see langword="null"/> (written as 1).</param>
    /// <param name="column">The column number, or <see langword="null"/> (written as 1).</param>
    /// <returns>The URL, or <see langword="null"/> when the format is empty or the path has no absolute form.</returns>
    public byte[]? Url(string path, ulong? line, ulong? column)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (format.IsEmpty)
        {
            return null;
        }

        byte[]? encoded = EncodedPath(path);
        return encoded is null ? null : format.Render(new HyperlinkValues(encoded, line, column, host, wslPrefix));
    }

    private byte[]? EncodedPath(string path)
    {
        if (path != lastPath)
        {
            string? absolute = absolutePath(path);
            lastEncodedPath = absolute is null ? null : HyperlinkPath.Encode(Encoding.UTF8.GetBytes(absolute), isWindows);
            lastPath = path;
        }

        return lastEncodedPath;
    }
}
