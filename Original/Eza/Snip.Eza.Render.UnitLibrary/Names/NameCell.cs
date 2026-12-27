using System.Globalization;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names.Icons;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render.Names;

/// <summary>Renders one entry's name cell: tree branches, icon, a FILE's parent, name or absolute path, quoting, hyperlink, colour and <c>-F</c> mark.</summary>
/// <remarks>
/// Measured on eza 0.23.5. The parts come in that order, each in its own style, with the shortest switch between two of them:
/// <c>ESC[1;90m└── ESC[0mESC[34mICON ESC[1mdeepESC[0m</c> in a tree and <c>ESC[34mICON ESC[36mt/ESC[1;34msubESC[0m</c> for the
/// FILE <c>t/sub</c>. The icon and its spacing are painted in the icon style: the name style's background turned into a
/// foreground when it has one (<c>di=1;34;41</c> paints the icon <c>31</c>), else its foreground, with no attribute. A
/// hyperlink holds the name alone: the style before it is reset first and the painted name sits inside
/// the link. The <c>-F</c> mark comes last, uncoloured. Under <c>--short-nix</c> an abbreviated hash is painted in the hash
/// style, and each part between hashes is quoted by itself (<c>3n4gpgvp…'-sp ace'</c>). A control character is written as an
/// escape in its own style (<c>ESC[1;34mdESC[0mESC[31m\u{1b}ESC[1;34mxESC[0m</c>), in a FILE's parent too, inside the quotes and the hyperlink, and the
/// width counts the escape as printed. At a terminal the C1 controls are escaped with them (ADR-0415).
/// </remarks>
public static class NameCell
{
    /// <summary>Renders the cell.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="settings">The name options.</param>
    /// <param name="nameStyle">The name's colour (<see cref="EzaTheme.FileNameStyle"/>), or <see cref="AnsiStyle.Plain"/> when colours are off.</param>
    /// <param name="punctuationStyle">The style of a tree's branches and of a hash <c>--short-nix</c> abbreviates (<c>xx</c>), or <see langword="null"/> when colours are off.</param>
    /// <param name="parentStyle">The style of a FILE's parent (<c>lp</c>), or <see langword="null"/> when colours are off.</param>
    /// <param name="escapeStyle">The style of a control character's escape (<c>cc</c>), or <see langword="null"/> when colours are off.</param>
    /// <returns>The cell's text and display width.</returns>
    public static GridCell Render(EntryName entry, NameSettings settings, AnsiStyle nameStyle, AnsiStyle? punctuationStyle = null, AnsiStyle? parentStyle = null, AnsiStyle? escapeStyle = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(nameStyle);
        AnsiStyle punctuation = punctuationStyle ?? AnsiStyle.Plain;
        AnsiStyle escape = escapeStyle ?? AnsiStyle.Plain;
        (string Text, AnsiStyle Style)[] before = Before(entry, settings, nameStyle, punctuation, parentStyle ?? AnsiStyle.Plain, escape);
        (string Text, AnsiStyle Style)[] name = Spans(DisplayedPath(entry, settings.Absolute), settings, nameStyle, punctuation, escape);
        GridCell cell = settings.Hyperlink && entry.ResolvedPath is { } linked
            ? Linked(PaintedSpans.Join(before), PaintedSpans.Join(name), linked)
            : PaintedSpans.Join([.. before, .. name]);
        string mark = Mark(entry, settings);
        return new GridCell(cell.Text + mark, cell.DisplayWidth + mark.Length);
    }

    /// <summary>Quotes a name and splits it into the parts painted in their own styles, its control characters escaped.</summary>
    /// <param name="name">The name or path.</param>
    /// <param name="settings">The name options.</param>
    /// <param name="nameStyle">The name's colour.</param>
    /// <param name="hashStyle">The style of a hash <c>--short-nix</c> abbreviates.</param>
    /// <param name="escapeStyle">The style of a control character's escape.</param>
    /// <returns>Each part's text and style, in order; one part without a hash or a control character.</returns>
    internal static (string Text, AnsiStyle Style)[] Spans(string name, NameSettings settings, AnsiStyle nameStyle, AnsiStyle hashStyle, AnsiStyle escapeStyle) =>
        settings.ShortNix
            ? [.. NixStoreName.Split(name).SelectMany(part => part.IsHash ? [(part.Text, hashStyle)] : ControlCharacters.Spans(NameQuoting.QuoteUnescaped(part.Text, settings.Quote), nameStyle, escapeStyle, settings.OutputIsTerminal))]
            : [.. ControlCharacters.Spans(NameQuoting.QuoteUnescaped(name, settings.Quote), nameStyle, escapeStyle, settings.OutputIsTerminal)];

    // What stands before the name: a tree's branches, the icon and a FILE's parent.
    private static (string Text, AnsiStyle Style)[] Before(EntryName entry, NameSettings settings, AnsiStyle nameStyle, AnsiStyle punctuation, AnsiStyle parent, AnsiStyle escape) =>
    [
        .. Span(entry.Branches, punctuation),
        .. Span(IconAndSpacing(entry, settings), IconStyle(nameStyle)),
        .. ControlCharacters.Spans(entry.Parent, parent, escape, settings.OutputIsTerminal),
    ];

    private static string Mark(EntryName entry, NameSettings settings) =>
        settings.Classify ? ClassifyMark.For(entry.ClassifyKind, entry.IsExecutable) : string.Empty;

    private static (string Text, AnsiStyle Style)[] Span(string text, AnsiStyle style) => text.Length == 0 ? [] : [(text, style)];

    private static GridCell Linked(GridCell before, GridCell name, string path) =>
        new(before.Text + FileHyperlink.Open(path) + name.Text + FileHyperlink.Close, before.DisplayWidth + name.DisplayWidth);

    private static string IconAndSpacing(EntryName entry, NameSettings settings) => settings.ShowIcons
        ? FileIcon.For(entry.IconKind, entry.FileName, entry.IsEmptyDirectory) + new string(' ', checked((int)settings.IconSpacing))
        : string.Empty;

    private static string DisplayedPath(EntryName entry, AbsoluteMode absolute) => absolute switch
    {
        AbsoluteMode.On => entry.AbsolutePath,
        AbsoluteMode.Follow => entry.ResolvedPath ?? entry.Name,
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
            : (int.Parse(background, CultureInfo.InvariantCulture) - 10).ToString(CultureInfo.InvariantCulture);
}
