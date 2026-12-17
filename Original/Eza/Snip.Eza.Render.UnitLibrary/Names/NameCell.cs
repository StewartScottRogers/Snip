using System.Text;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names.Icons;

namespace Snip.Eza.Render.Names;

/// <summary>Renders one entry's name cell: icon, name or absolute path, quoting, hyperlink, colour and <c>-F</c> mark.</summary>
/// <remarks>
/// Measured on eza 0.23.5. The icon and its spacing are painted in the icon style: the name style's background turned into a
/// foreground when it has one (<c>di=1;34;41</c> paints the icon <c>31</c>), else its foreground, with no attribute. Without a
/// hyperlink the name follows with the shortest switch from the icon style to the name style
/// (<c>ESC[33m ICON ESC[1;4mCargo.toml ESC[0m</c>); with one, the icon style is reset first and the painted name sits inside
/// the link. The <c>-F</c> mark comes last, uncoloured.
/// </remarks>
public static class NameCell
{
    /// <summary>Renders the cell.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="settings">The name options.</param>
    /// <param name="nameStyle">The name's colour (<see cref="EzaTheme.FileNameStyle"/>), or <see cref="AnsiStyle.Plain"/> when colours are off.</param>
    /// <returns>The cell's text and display width.</returns>
    public static GridCell Render(EntryName entry, NameSettings settings, AnsiStyle nameStyle)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(nameStyle);
        string name = NameQuoting.Apply(DisplayedPath(entry, settings.Absolute), settings.Quote);
        string mark = settings.Classify ? ClassifyMark.For(entry.ClassifyKind, entry.IsExecutable) : string.Empty;
        StringBuilder text = new();
        int width = NameWidth.Of(name) + mark.Length;
        AnsiStyle iconStyle = IconStyle(nameStyle);
        if (settings.ShowIcons)
        {
            string iconAndSpacing = FileIcon.For(entry.IconKind, entry.FileName, entry.IsEmptyDirectory) + new string(' ', checked((int)settings.IconSpacing));
            text.Append(iconStyle.Prefix).Append(iconAndSpacing);
            width += 1 + (int)settings.IconSpacing;
        }
        else
        {
            iconStyle = AnsiStyle.Plain;
        }

        if (settings.Hyperlink)
        {
            text.Append(AnsiStyle.Infix(iconStyle, AnsiStyle.Plain))
                .Append(FileHyperlink.Open(entry.ResolvedPath))
                .Append(nameStyle.Paint(name))
                .Append(FileHyperlink.Close);
        }
        else
        {
            text.Append(AnsiStyle.Infix(iconStyle, nameStyle)).Append(name).Append(nameStyle.IsPlain ? string.Empty : AnsiStyle.Reset);
        }

        text.Append(mark);
        return new GridCell(text.ToString(), width);
    }

    private static string DisplayedPath(EntryName entry, AbsoluteMode absolute) => absolute switch
    {
        AbsoluteMode.On => entry.AbsolutePath,
        AbsoluteMode.Follow => entry.ResolvedPath,
        _ => entry.Name,
    };

    private static AnsiStyle IconStyle(AnsiStyle nameStyle)
    {
        string? background = nameStyle.Background;
        string? foreground = background is null ? nameStyle.Foreground : ForegroundOf(background);
        return new AnsiStyle(AnsiAttributes.None, foreground);
    }

    private static string ForegroundOf(string background) =>
        background.StartsWith("48;", StringComparison.Ordinal)
            ? "38" + background[2..]
            : (int.Parse(background, System.Globalization.CultureInfo.InvariantCulture) - 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
}
