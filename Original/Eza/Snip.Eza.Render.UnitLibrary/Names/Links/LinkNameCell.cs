using System.Text;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.Names.Links;

/// <summary>Renders a symbolic link's name cell with its target, as eza's one-line and long views print it: <c>link -&gt; target</c>.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux x86_64 and Windows x64). The link's own name is the <see cref="NameCell"/> (icon, quoting,
/// <c>--absolute</c>, hyperlink) without a <c>-F</c> mark, then a space, the arrow and a space, each part reset on its own:
/// <c>ESC[36mlinkESC[0m ESC[1;90m-&gt;ESC[0m ESC[36msub/ESC[0min.txt</c>. A resolving target's directory is painted in the
/// <c>lp</c> style, separator included, and its name follows by the shortest switch to the target's own style
/// (<c>ESC[36m/dev/ESC[1;33mnull</c>); <c>-F</c> marks the target by its resolved kind, after the reset (<c>ESC[1;34msubESC[0m/</c>).
/// A broken target is printed whole as stored, quoted as one name, with no mark; its link gets no hyperlink, and
/// <c>--absolute=follow</c> prints the link's name instead of a path that does not resolve.
/// </remarks>
public static class LinkNameCell
{
    private const string Arrow = "->";

    /// <summary>Renders the cell.</summary>
    /// <param name="link">The link itself; its <see cref="EntryName.IconKind"/> is its target's kind, or a file's when broken.</param>
    /// <param name="target">The link's target.</param>
    /// <param name="settings">The name options.</param>
    /// <param name="linkStyle">The link's name style (<c>ln</c>), or <see cref="AnsiStyle.Plain"/> when colours are off.</param>
    /// <param name="targetStyle">The resolved target's name style (<see cref="EzaTheme.FileNameStyle"/>, or <c>mp</c> for a mount point); unused when broken.</param>
    /// <param name="styles">The arrow and target styles (<see cref="LinkStyles.FromTheme"/>, or <see cref="LinkStyles.Plain"/>).</param>
    /// <param name="flavour">The platform's path rules.</param>
    /// <returns>The cell's text and display width.</returns>
    public static GridCell Render(EntryName link, LinkTarget target, NameSettings settings, AnsiStyle linkStyle, AnsiStyle targetStyle, LinkStyles styles, LinkPathFlavour flavour)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(targetStyle);
        ArgumentNullException.ThrowIfNull(styles);
        GridCell name = NameCell.Render(link, LinkNameSettings(settings, target.IsBroken), linkStyle);
        AnsiStyle arrowStyle = target.IsBroken ? styles.BrokenArrow : styles.Arrow;
        string targetPath = LinkTargetPath.WithoutVerbatimPrefix(target.Path, flavour);
        (string text, int width) = target.IsBroken
            ? BrokenTarget(targetPath, settings.Quote, styles.BrokenTarget)
            : ResolvingTarget(LinkTargetPath.Split(targetPath, flavour), settings.Quote, styles.TargetDirectory, targetStyle);
        string mark = settings.Classify && !target.IsBroken ? ClassifyMark.For(target.Kind, target.IsExecutable) : string.Empty;
        StringBuilder cell = new StringBuilder(name.Text).Append(' ').Append(arrowStyle.Paint(Arrow)).Append(' ').Append(text).Append(mark);
        return new GridCell(cell.ToString(), name.DisplayWidth + 2 + Arrow.Length + width + mark.Length);
    }

    private static NameSettings LinkNameSettings(NameSettings settings, bool isBroken)
    {
        NameSettings withoutMark = settings with { Classify = false };
        return isBroken
            ? withoutMark with { Hyperlink = false, Absolute = settings.Absolute == AbsoluteMode.Follow ? AbsoluteMode.Off : settings.Absolute }
            : withoutMark;
    }

    private static (string Text, int Width) BrokenTarget(string path, bool quote, AnsiStyle style)
    {
        string quoted = NameQuoting.Apply(path, quote);
        return (style.Paint(quoted), NameWidth.Of(quoted));
    }

    private static (string Text, int Width) ResolvingTarget(LinkTargetParts parts, bool quote, AnsiStyle directoryStyle, AnsiStyle nameStyle)
    {
        string name = NameQuoting.Apply(parts.Name, quote);
        if (parts.Directory is null)
        {
            return (nameStyle.Paint(name), NameWidth.Of(name));
        }

        string directory = NameQuoting.Apply(parts.Directory, quote) + parts.Separator;
        string nameEnd = nameStyle.IsPlain ? string.Empty : AnsiStyle.Reset;
        string text = directoryStyle.Prefix + directory + AnsiStyle.Infix(directoryStyle, nameStyle) + name + nameEnd;
        return (text, NameWidth.Of(directory) + NameWidth.Of(name));
    }
}
