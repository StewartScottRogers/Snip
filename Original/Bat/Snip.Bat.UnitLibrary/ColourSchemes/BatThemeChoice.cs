using Snip.Bat.Options;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Bat.ColourSchemes;

/// <summary>Chooses the theme of one run from its options and, under <c>--theme=auto</c>, the terminal's colour scheme, or under
/// <c>--theme=auto:system</c> on macOS the system's appearance.</summary>
/// <param name="system">The environment and the terminal.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatThemeChoice(BatSystem system, SnipInvocation invocation)
{
    private readonly TerminalColourSchemeDetector detector = new(system, invocation.Output);

    /// <summary>Chooses the theme's name.</summary>
    /// <param name="options">The parsed options, which hold the <c>BAT_THEME</c> variables already.</param>
    /// <param name="isThemeUsed">Whether the theme can change what is printed; when it cannot, the terminal is not asked.</param>
    /// <returns>The name.</returns>
    public string SelectName(BatOptions options, bool isThemeUsed) => ThemeSelector.SelectThemeName(
        ThemeOptions.FromArguments(options.Theme, options.ThemeDark, options.ThemeLight, _ => null),
        isThemeUsed ? detector : null,
        invocation.Error,
        system.MappingPlatform == MappingPlatform.MacOS ? () => MacAppearance.ReadColourScheme(system.ReadVariable("HOME")) : null);

    /// <summary>Asks the terminal for its colour scheme whatever the options say, as <c>--diagnostic</c> does.</summary>
    /// <returns>The colour scheme, or <see langword="null"/> when the terminal does not tell or may not be opened (ADR-0213).</returns>
    public ColourScheme? DetectColourScheme() => SideEffectGate.IsRefusing ? null : detector.Detect();
}
