using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>--list-themes</c> (<c>list_themes</c>, src/bin/bat/main.rs): the theme names, and in colour a
/// Rust sample highlighted in each theme below its name.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
/// <param name="themes">Chooses the theme marked as the default.</param>
internal sealed class BatThemeListing(BatSystem system, SnipInvocation invocation, BatThemeChoice themes)
{
    /// <summary>Prints the list.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="settings">The run's settings.</param>
    /// <returns>The exit code.</returns>
    public int Print(BatOptions options, BatSettings settings)
    {
        string selected = themes.SelectName(options, isThemeUsed: !settings.LoopThrough);
        return new PagedOutput(system, invocation).Print(settings.Paging, settings.Coloured, (target, _) => Print(settings, selected, target));
    }

    private int Print(BatSettings settings, string selected, SnipInvocation target)
    {
        if (settings.Coloured)
        {
            PrintPreviews(settings, selected, target);
        }
        else
        {
            ThemeListing.Write(target.Output, settings.Assets.ThemeNames, selected, settings.LoopThrough);
        }

        return 0;
    }

    private void PrintPreviews(BatSettings settings, string selected, SnipInvocation target)
    {
        BatInput sample = BatInput.FromText(BatInformationTexts.ThemePreview(system.Windows));
        foreach (string theme in settings.Assets.ThemeNames)
        {
            using StringWriter name = new();
            ThemeListing.Write(name, [theme], selected, namesOnly: false);
            target.Output.Write(DecorationColours.Paint("1", theme) + name.ToString()[theme.Length..] + "\n");
            BatSettings preview = settings with { ThemeName = theme, Language = "Rust", Components = StyleComponent.None };
            _ = new BatController(preview, system, target).Run([sample]);
            target.Output.Write("\n");
        }

        target.Output.Write($"Further themes can be installed to '{Path.Combine(system.ConfigDirectory, "themes")}', and are added to the cache with `bat cache --build`. For more information, see:\n\n  https://github.com/sharkdp/bat#adding-new-themes");
    }
}
