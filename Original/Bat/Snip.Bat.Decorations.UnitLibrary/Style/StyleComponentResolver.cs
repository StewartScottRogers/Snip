namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Turns bat's <c>--style</c> lists, <c>-n</c>, <c>-b</c>, <c>-p</c> and <c>--decorations=never</c> into the
/// components bat 0.27.0 draws.
/// </summary>
/// <remarks>
/// A list that names a component without a sign replaces what earlier lists chose; <c>+name</c> adds and
/// <c>-name</c> removes, starting from <c>auto</c>. With no list at all bat draws <c>default</c>; <c>auto</c> is
/// <c>default</c> when standard output is a terminal and <c>plain</c> when it is not.
/// </remarks>
public static class StyleComponentResolver
{
    /// <summary>bat's warning when <c>rule</c> is removed because <c>grid</c> is also on.</summary>
    public const string RuleHiddenByGridWarning = "Style 'rule' is a subset of style 'grid', 'rule' will not be visible.";

    /// <summary>The components of <c>default</c>.</summary>
    public const StyleComponent DefaultComponents =
        StyleComponent.Changes | StyleComponent.Grid | StyleComponent.HeaderFilename | StyleComponent.LineNumbers | StyleComponent.Snip;

    /// <summary>The components of <c>full</c>.</summary>
    public const StyleComponent FullComponents = DefaultComponents | StyleComponent.HeaderFilesize;

    /// <summary>
    /// Resolves the components bat draws for <paramref name="request"/>.
    /// </summary>
    /// <param name="request">The style settings from the command line and environment.</param>
    /// <returns>The components, or the error for the first unknown style.</returns>
    public static StyleResolution Resolve(StyleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.DecorationsNever || request.PlainCount > 0)
        {
            return new StyleResolution(StyleComponent.None, false, null);
        }

        if (request.NumberOnly)
        {
            return new StyleResolution(StyleComponent.LineNumbers, false, null);
        }

        return request.StyleLists.Count == 0
            ? new StyleResolution(DefaultComponents, false, null)
            : ResolveLists(request.StyleLists, request.OutputIsTerminal ? DefaultComponents : StyleComponent.None);
    }

    private static StyleResolution ResolveLists(IReadOnlyList<string> lists, StyleComponent automatic)
    {
        StyleComponent components = automatic;
        foreach (string list in lists)
        {
            string? unknown = ApplyList(list, automatic, ref components);
            if (unknown is not null)
            {
                return new StyleResolution(StyleComponent.None, false, $"Unknown style '{unknown}'");
            }
        }

        bool ruleHidden = components.HasFlag(StyleComponent.Grid | StyleComponent.Rule);
        return new StyleResolution(components & ~(ruleHidden ? StyleComponent.Rule : StyleComponent.None), ruleHidden, null);
    }

    private static string? ApplyList(string list, StyleComponent automatic, ref StyleComponent components)
    {
        string[] names = list.Split(',');
        if (!names.All(IsModifier))
        {
            components = StyleComponent.None;
        }

        foreach (string name in names)
        {
            string bare = name.TrimStart('+', '-');
            if (!NamedComponents.TryGetValue(bare, out StyleComponent named))
            {
                return bare;
            }

            named = bare == "auto" ? automatic : named;
            components = name.StartsWith('-') ? components & ~named : components | named;
        }

        return null;
    }

    private static bool IsModifier(string name) => name.StartsWith('+') || name.StartsWith('-');

    private static readonly Dictionary<string, StyleComponent> NamedComponents = new(StringComparer.Ordinal)
    {
        ["default"] = DefaultComponents,
        ["full"] = FullComponents,
        ["auto"] = StyleComponent.None,
        ["plain"] = StyleComponent.None,
        ["changes"] = StyleComponent.Changes,
        ["grid"] = StyleComponent.Grid,
        ["rule"] = StyleComponent.Rule,
        ["header"] = StyleComponent.HeaderFilename,
        ["header-filename"] = StyleComponent.HeaderFilename,
        ["header-filesize"] = StyleComponent.HeaderFilesize,
        ["numbers"] = StyleComponent.LineNumbers,
        ["snip"] = StyleComponent.Snip,
    };
}
