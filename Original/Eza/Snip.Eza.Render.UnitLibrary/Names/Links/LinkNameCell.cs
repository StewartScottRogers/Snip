using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render.Names.Links;

/// <summary>Renders a symbolic link's name cell with its target, as eza's one-line, tree and long views print it: <c>link -&gt; target</c>.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux x86_64 and Windows x64). The link's own name is the <see cref="NameCell"/> (branches, icon,
/// parent, quoting, <c>--absolute</c>, hyperlink) without a <c>-F</c> mark, then a space, the arrow and a space, each part reset on its own:
/// <c>ESC[36mlinkESC[0m ESC[1;90m-&gt;ESC[0m ESC[36msub/ESC[0min.txt</c>. A resolving target's directory is painted in the
/// <c>lp</c> style, separator included, and its name follows by the shortest switch to the target's own style
/// (<c>ESC[36m/dev/ESC[1;33mnull</c>); <c>-F</c> marks the target by its resolved kind, after the reset (<c>ESC[1;34msubESC[0m/</c>).
/// <c>--short-nix</c> abbreviates the hashes of a resolving target, those in its name painted <c>xx</c> and those in its
/// directory <c>lp</c>. A broken target is printed whole as stored, quoted as one name, with no mark and no hash abbreviated.
/// Control characters are escaped in every part, painted <c>cc</c>, or in a broken target <c>cc</c> overlaid with <c>bO</c>;
/// at a terminal the C1 controls are among them (<see cref="NameSettings.OutputIsTerminal"/>).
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
        GridCell name = NameCell.Render(link, settings with { Classify = false }, linkStyle, styles.Arrow, styles.TargetDirectory, styles.Escape);
        AnsiStyle arrowStyle = target.IsBroken ? styles.BrokenArrow : styles.Arrow;
        GridCell shown = target.IsBroken
            ? PaintedSpans.Join(ControlCharacters.Spans(NameQuoting.QuoteUnescaped(target.Path, settings.Quote), styles.BrokenTarget, styles.BrokenTargetEscape, settings.OutputIsTerminal))
            : ResolvingTarget(LinkTargetPath.Split(target.Path, flavour), settings, targetStyle, styles);
        string mark = settings.Classify && !target.IsBroken ? ClassifyMark.For(target.Kind, target.IsExecutable) : string.Empty;
        return new GridCell(
            $"{name.Text} {arrowStyle.Paint(Arrow)} {shown.Text}{mark}",
            name.DisplayWidth + 2 + Arrow.Length + shown.DisplayWidth + mark.Length);
    }

    private static GridCell ResolvingTarget(LinkTargetParts parts, NameSettings settings, AnsiStyle nameStyle, LinkStyles styles)
    {
        (string Text, AnsiStyle Style)[] name = NameCell.Spans(parts.Name, settings, nameStyle, styles.Arrow, styles.Escape);
        if (parts.Directory is not { } directory)
        {
            return PaintedSpans.Join(name);
        }

        string shown = settings.ShortNix ? NixStoreName.Shorten(directory) : directory;
        return PaintedSpans.Join([.. ControlCharacters.Spans(NameQuoting.QuoteUnescaped(shown, settings.Quote) + parts.Separator, styles.TargetDirectory, styles.Escape, settings.OutputIsTerminal), .. name]);
    }
}
