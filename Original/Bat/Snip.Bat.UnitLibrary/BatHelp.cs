using Snip.Bat.ColourSchemes;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>--help</c> and <c>-h</c> (<c>App::display_help</c>, src/bin/bat/app.rs): the help text printed as an
/// input of its own, in the Command Help syntax and 24-bit colour at a terminal or with <c>--color=always</c>, and paged even when piped.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
/// <param name="terminal">The terminal the run writes to.</param>
/// <param name="themes">Chooses the theme.</param>
internal sealed class BatHelp(BatSystem system, SnipInvocation invocation, TerminalState terminal, BatThemeChoice themes)
{
    /// <summary>Prints the help.</summary>
    /// <param name="options">The parsed options; bat reads <c>--color</c> here, not <c>-f</c>.</param>
    public void Print(BatOptions options)
    {
        string text = options.ShortHelp ? BatInformationTexts.ShortHelp : BatInformationTexts.LongHelp(system.HasCacheSubcommand);
        bool coloured = options.Color == BatWhen.Always || (terminal.IsOutput && options.Color != BatWhen.Never); // Whatever NO_COLOR says (measured).
        string themeName = themes.SelectName(options, isThemeUsed: coloured);
        BatAssets assets = BatAssets.Load(system, !options.NoCustomAssets, invocation.Error);
        BatSettings settings = BatSettings.ForHelp(themeName, options, coloured, assets);

        try
        {
            _ = new PagedOutput(system, invocation).Print(
                settings.Paging,
                coloured,
                (target, _) =>
                {
                    _ = new BatController(settings, system, target).Run([BatInput.FromText(text)]);
                    return 0;
                });
        }
        catch (BatErrorException)
        {
            // bat drops an error here, such as a pager command it refuses: it prints nothing and exits with 0 (measured).
        }
    }
}
