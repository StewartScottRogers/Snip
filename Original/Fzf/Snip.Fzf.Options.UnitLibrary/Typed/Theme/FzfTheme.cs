namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>
/// fzf 0.76.0's colour theme after its options: <c>Options.Theme</c>, built from every <c>--color</c>,
/// <c>--no-color</c>, <c>+2</c> and <c>--style</c> in the order read, and <c>Options.BaseTheme</c>, the base
/// scheme the finder resolves unset elements against.
/// </summary>
/// <param name="BaseTheme">The base scheme a <c>--color</c>, <c>--no-color</c> or <c>NO_COLOR</c> chose, or <see langword="null"/> for the terminal's default (<see cref="FzfColorTheme.ForColorDepth"/>).</param>
/// <param name="Theme">The theme the options built.</param>
public sealed record FzfTheme(FzfColorTheme? BaseTheme, FzfColorTheme Theme)
{
    /// <summary>The environment variable that, when set and not empty, turns colour off before any option.</summary>
    public const string NoColorVariable = "NO_COLOR";

    /// <summary>
    /// The theme the options leave, as fzf 0.76.0 builds it: <c>NO_COLOR</c> starts from no colour, then each
    /// option in <see cref="FzfOptions.InteractiveOrder"/> applies in turn. <c>--color</c> merges its
    /// specification (and a base scheme it names replaces both themes); <c>--color</c> without a value empties the
    /// theme; <c>+2</c> replaces the theme with <see cref="FzfColorTheme.Default16"/>; <c>--no-color</c> replaces
    /// both with <see cref="FzfColorTheme.NoColor"/>; <c>--style</c> unsets the gutter's colour.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The theme.</returns>
    public static FzfTheme From(FzfOptions options, Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        FzfTheme start = string.IsNullOrEmpty(readEnvironmentVariable(NoColorVariable))
            ? new FzfTheme(null, FzfColorTheme.Empty)
            : new FzfTheme(FzfColorTheme.NoColor, FzfColorTheme.NoColor);
        return options.InteractiveOrder.Aggregate(start, (theme, option) => theme.Apply(option.Key, option.Value));
    }

    /// <summary>The base theme the finder resolves against: <see cref="BaseTheme"/>, or else <paramref name="rendererDefault"/>.</summary>
    /// <param name="rendererDefault">The terminal's default theme (<see cref="FzfColorTheme.ForColorDepth"/>).</param>
    /// <returns>The base theme.</returns>
    public FzfColorTheme BaseThemeOr(FzfColorTheme rendererDefault) => BaseTheme ?? rendererDefault;

    private FzfTheme Apply(string name, string? value) => name switch
    {
        "color" => ApplyColor(value),
        "+2" => this with { Theme = FzfColorTheme.Default16 },
        "no-color" => new FzfTheme(FzfColorTheme.NoColor, FzfColorTheme.NoColor),
        "style" => this with { Theme = Theme.With(FzfThemeElement.Gutter, FzfColorAttribute.Undefined) },
        _ => this,
    };

    private FzfTheme ApplyColor(string? specification)
    {
        if (string.IsNullOrEmpty(specification))
        {
            return this with { Theme = FzfColorTheme.Empty };
        }

        (FzfColorTheme? baseTheme, FzfColorTheme theme) = FzfThemeSpecification.Apply(Theme, specification);
        return new FzfTheme(baseTheme ?? BaseTheme, theme);
    }
}
