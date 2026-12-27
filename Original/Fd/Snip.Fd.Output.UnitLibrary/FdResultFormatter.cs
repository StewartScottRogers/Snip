namespace Snip.Fd.Output;

/// <summary>
/// Turns one search result into the exact text fd 10.5.2 prints for it: the path (or the
/// <c>--format</c> template, which fd never colours), a trailing separator after a directory when
/// no template is given, and the newline or NUL terminator. With a colour table, the parent, the
/// name and a directory's trailing separator are painted separately, as fd does (ADR-0020). At a
/// terminal, control and invisible characters are written as text.
/// </summary>
/// <param name="settings">How results are printed.</param>
/// <param name="colours">The colours to paint with (<c>--color always</c>), or <see langword="null"/> to print plain.</param>
public sealed class FdResultFormatter(FdOutputSettings settings, FdColourTable? colours = null)
{
    /// <summary>Formats one result.</summary>
    /// <param name="path">The result's path as the walk produced it: the search path joined with the entry's relative path.</param>
    /// <param name="isDirectory">Whether the result is a directory.</param>
    /// <param name="nameStyle">The SGR parameters its name is painted with when results are coloured, or <see langword="null"/> for a plain name.</param>
    /// <param name="url">The address the result links to (<c>--hyperlink</c>), or <see langword="null"/> for no link.</param>
    /// <returns>The text fd prints for the result, terminator included.</returns>
    public string FormatResult(string path, bool isDirectory, string? nameStyle = null, string? url = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        string shown = settings.StripCurrentDirectoryPrefix
            ? FdPathText.StripCurrentDirectory(path, settings.NativeSeparator)
            : path;
        string body = settings.Format is not null
            ? Shown(settings.Format.Render(shown, settings.NativeSeparator, settings.PathSeparator))
            : colours is null
                ? FormatPath(shown, isDirectory)
                : FormatColouredPath(shown, isDirectory, nameStyle, colours.DirectoryStyle);
        if (url is not null)
        {
            body = $"\x1b]8;;{url}\x1b\\{body}\x1b]8;;\x1b\\";
        }

        return body + (settings.NullSeparator ? "\0" : "\n");
    }

    private string Separator => settings.PathSeparator ?? settings.NativeSeparator.ToString();

    private string Shown(string text) => settings.EscapesInvisibleCharacters ? FdInvisibleText.Escape(text) : text;

    private string FormatPath(string path, bool isDirectory)
    {
        string printed = Shown(FdPathText.ReplaceSeparator(path, settings.NativeSeparator, settings.PathSeparator));
        return isDirectory ? printed + Separator : printed;
    }

    private string FormatColouredPath(string path, bool isDirectory, string? nameStyle, string? directoryStyle)
    {
        int nameStart = FdPathText.NameStart(path, settings.NativeSeparator);

        string name = Shown(path[nameStart..]);
        string parent = Shown(FdPathText.ReplaceSeparator(path[..nameStart], settings.NativeSeparator, settings.PathSeparator));
        string printed = (nameStart == 0 ? string.Empty : FdColourText.Paint(directoryStyle, parent)) + FdColourText.Paint(nameStyle, name);
        return isDirectory ? printed + FdColourText.Paint(directoryStyle, Separator) : printed;
    }
}
