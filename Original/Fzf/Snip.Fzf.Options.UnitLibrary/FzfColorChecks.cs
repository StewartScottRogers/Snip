using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's check of a <c>--color</c> specification, its <c>parseTheme</c> (<see cref="FzfThemeSpecification"/>).</summary>
internal static class FzfColorChecks
{
    /// <summary>Checks a colour specification and gives it back unchanged; as fzf does, the last bad entry is the one named.</summary>
    public static string? CheckColor(string? value)
    {
        FzfThemeSpecification.Apply(FzfColorTheme.Empty, value ?? string.Empty);
        return value;
    }
}
