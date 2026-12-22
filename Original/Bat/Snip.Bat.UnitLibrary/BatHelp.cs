using Snip.Bat.Options;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>--help</c> and <c>-h</c> (<c>App::display_help</c>, src/bin/bat/app.rs): the help text printed as an
/// input of its own, in the Command Help syntax and 24-bit colour with <c>--color=always</c>.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatHelp(BatSystem system, SnipInvocation invocation)
{
    /// <summary>Prints the help.</summary>
    /// <param name="options">The parsed options; bat reads <c>--color</c> here, not <c>-f</c>.</param>
    public void Print(BatOptions options)
    {
        string text = options.ShortHelp ? BatInformationTexts.ShortHelp : BatInformationTexts.LongHelp;
        string themeName = ThemeSelector.SelectThemeName(ThemeOptions.FromArguments(options.Theme, options.ThemeDark, options.ThemeLight, _ => null), invocation.Error);
        BatSettings settings = BatSettings.ForHelp(themeName, options.Color == BatWhen.Always);
        _ = new BatController(settings, system, invocation).Run([BatInput.FromText(text)]);
    }
}
