using Snip.Bat.Decorations.Style;
using Snip.Bat.Options;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>bat's <c>--list-themes</c> (<c>list_themes</c>, src/bin/bat/main.rs): the theme names, and in colour a
/// Rust sample highlighted in each theme below its name.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatThemeListing(BatSystem system, SnipInvocation invocation)
{
    /// <summary>Prints the list.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="settings">The run's settings.</param>
    public void Print(BatOptions options, BatSettings settings)
    {
        string selected = ThemeSelector.SelectThemeName(ThemeOptions.FromArguments(options.Theme, options.ThemeDark, options.ThemeLight, _ => null), invocation.Error);
        if (settings.Coloured)
        {
            PrintPreviews(settings, selected);
        }
        else
        {
            ThemeListing.Write(invocation.Output, EmbeddedThemes.Names, selected, settings.LoopThrough);
        }
    }

    private void PrintPreviews(BatSettings settings, string selected)
    {
        BatInput sample = BatInput.FromText(BatInformationTexts.ThemePreview(system.Windows));
        foreach (string theme in EmbeddedThemes.Names)
        {
            using StringWriter name = new();
            ThemeListing.Write(name, [theme], selected, namesOnly: false);
            invocation.Output.Write(DecorationColours.Paint("1", theme) + name.ToString()[theme.Length..] + "\n");
            BatSettings preview = settings with { ThemeName = theme, Language = "Rust", Components = StyleComponent.None };
            _ = new BatController(preview, system, invocation).Run([sample]);
            invocation.Output.Write("\n");
        }

        invocation.Output.Write($"Further themes can be installed to '{Path.Combine(system.ConfigDirectory, "themes")}', and are added to the cache with `bat cache --build`. For more information, see:\n\n  https://github.com/sharkdp/bat#adding-new-themes");
    }
}
