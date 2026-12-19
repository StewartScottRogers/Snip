using Snip.Fzf.Options.Typed.Theme;
using E = Snip.Fzf.Options.Typed.Theme.FzfThemeElement;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// fzf 0.76.0's <c>tui.InitTheme</c> (src/tui/tui.go, MIT): resolves every element the options left unset from
/// the base scheme or from the element it inherits from, adds <c>--bold</c>'s bold and <c>--black</c>'s background,
/// and marks matches, the current line and the gutter by attributes when the base scheme has no colour.
/// </summary>
internal sealed class FzfThemeResolver
{
    private static readonly E[] Boldified = [E.CurrentFg, E.CurrentHighlight, E.Prompt, E.Input, E.Pointer, E.Spinner];
    private static readonly E[] RootsFromBase = [E.Input, E.Fg, E.Bg, E.CurrentBg, E.Prompt];
    private static readonly E[] MarksFromBase = [E.Spinner, E.Info, E.Pointer, E.Marker, E.Header, E.Footer];

    private readonly Dictionary<E, ThemeColour> theme;
    private readonly FzfColorTheme baseTheme;
    private readonly FzfStyleSettings settings;

    private FzfThemeResolver(FzfColorTheme theme, FzfColorTheme baseTheme, FzfStyleSettings settings)
    {
        this.theme = Enum.GetValues<E>().ToDictionary(element => element, element => ThemeColour.From(theme[element]));
        this.baseTheme = baseTheme;
        this.settings = settings;
    }

    /// <summary>The attribute bits <c>InitTheme</c> keeps for the <c>--nth</c> parts of the current line (<c>NthCurrentAttr</c>).</summary>
    public int NthCurrentAttributes { get; private set; }

    /// <summary>The attribute bits <c>InitTheme</c> keeps for the <c>--nth</c> parts of selected lines (<c>NthSelectedAttr</c>).</summary>
    public int NthSelectedAttributes { get; private set; }

    /// <summary>A resolved element.</summary>
    /// <param name="element">The element.</param>
    public ThemeColour this[E element] => theme[element];

    /// <summary>Resolves <paramref name="theme"/> against <paramref name="baseTheme"/> as <c>InitTheme</c> does.</summary>
    /// <param name="theme">The theme the options built.</param>
    /// <param name="baseTheme">The base scheme.</param>
    /// <param name="settings">Bold, black and the sections the layout has.</param>
    /// <returns>The resolved theme.</returns>
    public static FzfThemeResolver Resolve(FzfColorTheme theme, FzfColorTheme baseTheme, FzfStyleSettings settings)
    {
        FzfThemeResolver resolver = new(theme, baseTheme, settings);
        resolver.ApplyBlackAndBold();
        resolver.ResolveRootsAndMatches();
        resolver.ResolveCurrentLine();
        resolver.ResolveMarksAndBorder();
        resolver.ResolveSelectionAndQuery();
        resolver.ResolveGutterPreviewAndList();
        resolver.ResolveSections();
        return resolver;
    }

    private ThemeColour Base(E element) => ThemeColour.From(baseTheme[element]);

    private void Inherit(E element, E from) => theme[element] = ThemeColour.Overlay(theme[from], theme[element]);

    private void InheritFromBase(E element) => theme[element] = ThemeColour.Overlay(Base(element), theme[element]);

    private ThemeColour MarkWhenNoColour(E element, int attributes)
    {
        ThemeColour value = theme[element];
        return !baseTheme.Colored && value.IsUndefined ? value.WithAttributes(value.Attributes | attributes) : value;
    }

    private void ApplyBlackAndBold()
    {
        if (settings.Black)
        {
            theme[E.Bg] = new ThemeColour(FzfColor.Ansi(0), 0);
        }

        if (settings.Bold)
        {
            foreach (E element in Boldified)
            {
                ThemeColour value = theme[element];
                theme[element] = (value.Attributes & ThemeColour.Regular) == 0 ? value.WithAttributes(value.Attributes | ThemeColour.BoldForce) : value;
            }
        }
    }

    private void ResolveRootsAndMatches()
    {
        foreach (E element in RootsFromBase)
        {
            InheritFromBase(element);
        }

        theme[E.Highlight] = ThemeColour.Overlay(Base(E.Highlight), MarkWhenNoColour(E.Highlight, ThemeColour.Underline));
        Inherit(E.ListFg, E.Fg);
        Inherit(E.ListBg, E.Bg);
    }

    private void ResolveCurrentLine()
    {
        ThemeColour current = ThemeColour.Overlay(Base(E.CurrentFg), MarkWhenNoColour(E.CurrentFg, ThemeColour.Reverse));
        NthCurrentAttributes = current.Attributes;
        theme[E.CurrentFg] = theme[E.ListFg].Merge(current);
        ThemeColour currentMatch = MarkWhenNoColour(E.CurrentHighlight, ThemeColour.Reverse | ThemeColour.Underline);
        theme[E.CurrentHighlight] = ThemeColour.Overlay(Base(E.CurrentHighlight), currentMatch);
    }

    private void ResolveMarksAndBorder()
    {
        foreach (E element in MarksFromBase)
        {
            InheritFromBase(element);
        }

        ThemeColour border = theme[E.Border];
        if (Base(E.Border).IsUndefined && border.IsUndefined)
        {
            border = border.WithAttributes(ThemeColour.Dim);
        }

        theme[E.Border] = ThemeColour.Overlay(Base(E.Border), border);
        InheritFromBase(E.Label);
    }

    private void ResolveSelectionAndQuery()
    {
        NthSelectedAttributes = theme[E.SelectedFg].Attributes;
        theme[E.SelectedFg] = theme[E.ListFg].Merge(theme[E.SelectedFg]);
        Inherit(E.SelectedBg, E.ListBg);
        Inherit(E.SelectedHighlight, E.Highlight);
        theme[E.Ghost] = ThemeColour.Overlay(theme[E.Input], GhostOverInput(theme[E.Ghost]));
        Inherit(E.Disabled, E.Input);
    }

    private static ThemeColour GhostOverInput(ThemeColour ghost)
    {
        if (ghost.IsUndefined)
        {
            return ghost.WithAttributes(ThemeColour.Dim);
        }

        // As fzf: a ghost colour without attributes does not inherit the query's bold.
        return ghost.IsColorDefined && !ghost.IsAttributeDefined ? ghost.WithAttributes(ThemeColour.Regular) : ghost;
    }

    private void ResolveGutterPreviewAndList()
    {
        bool scrollbarDefined = theme[E.Scrollbar] != ThemeColour.Undefined;
        bool previewBorderDefined = theme[E.PreviewBorder] != ThemeColour.Undefined;
        theme[E.Gutter] = ThemeColour.Overlay(theme[E.CurrentBg], MarkWhenNoColour(E.Gutter, ThemeColour.Dim));
        Inherit(E.AltGutter, E.Gutter);
        Inherit(E.PreviewFg, E.Fg);
        Inherit(E.PreviewBg, E.Bg);
        Inherit(E.PreviewLabel, E.Label);
        Inherit(E.PreviewBorder, E.Border);
        Inherit(E.ListLabel, E.Label);
        Inherit(E.ListBorder, E.Border);
        Inherit(E.Separator, E.ListBorder);
        Inherit(E.Scrollbar, E.ListBorder);
        Inherit(E.GapLine, E.ListBorder);
        Inherit(E.PreviewScrollbar, scrollbarDefined && !previewBorderDefined ? E.Scrollbar : E.PreviewBorder);
    }

    private void ResolveSections()
    {
        theme[E.InputBg] = ThemeColour.Overlay(theme[E.Bg], theme[settings.HasInputWindow ? E.InputBg : E.ListBg]);
        Inherit(E.InputBorder, E.Border);
        Inherit(E.InputLabel, E.Label);
        theme[E.HeaderBg] = ThemeColour.Overlay(theme[E.Bg], theme[settings.HasHeaderWindow ? E.HeaderBg : E.ListBg]);
        Inherit(E.HeaderBorder, settings.HeaderInline ? E.ListBorder : E.Border);
        Inherit(E.HeaderLabel, E.Label);
        Inherit(E.FooterBg, E.Bg);
        Inherit(E.FooterBorder, settings.FooterInline ? E.ListBorder : E.Border);
        Inherit(E.FooterLabel, E.Label);
        if (theme[E.Nomatch].IsUndefined)
        {
            theme[E.Nomatch] = theme[E.Nomatch].WithAttributes(ThemeColour.Dim);
        }
    }
}
