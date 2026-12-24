using System.Reflection;
using Snip.Bat.Themes.Engine;

namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class EmbeddedThemesTests
{
    /// <summary>bat 0.27.0's <c>--list-themes</c>, piped (measured 2026-12-17, BL-110), without DarkNeon (ADR-0271).</summary>
    private static readonly string[] MeasuredNamesWithoutDarkNeon =
    [
        "1337", "Catppuccin Frappe", "Catppuccin Latte", "Catppuccin Macchiato", "Catppuccin Mocha", "Coldark-Cold", "Coldark-Dark",
        "Dracula", "GitHub", "Monokai Extended", "Monokai Extended Bright", "Monokai Extended Light", "Monokai Extended Origin",
        "Nord", "OneHalfDark", "OneHalfLight", "Solarized (dark)", "Solarized (light)", "Sublime Snazzy", "TwoDark", "ansi", "base16",
        "base16-256", "gruvbox-dark", "gruvbox-light", "zenburn",
    ];

    [TestMethod]
    public void Names_AreBatsListInItsOrderWithoutDarkNeon()
    {
        CollectionAssert.AreEqual(MeasuredNamesWithoutDarkNeon, EmbeddedThemes.Names.ToArray());
    }

    // Fails when a refresh of the assets brings the CC BY-SA 3.0 theme back, under its own file name or another.
    [TestMethod]
    public void Resources_NoneIsOrNamesDarkNeon()
    {
        Assembly assembly = typeof(EmbeddedThemes).Assembly;
        foreach (string name in assembly.GetManifestResourceNames())
        {
            using StreamReader reader = new(assembly.GetManifestResourceStream(name)!);
            string text = name + "\n" + reader.ReadToEnd();

            Assert.DoesNotContain("DarkNeon", text, StringComparison.OrdinalIgnoreCase, name);
            Assert.DoesNotContain("Dark Neon", text, StringComparison.OrdinalIgnoreCase, name);
            Assert.DoesNotContain("ShareAlike", text, StringComparison.OrdinalIgnoreCase, name);
        }
    }

    [TestMethod]
    public void Load_EveryEmbeddedTheme_Reads()
    {
        foreach (string name in EmbeddedThemes.Names)
        {
            Theme theme = EmbeddedThemes.Load(name);

            Assert.IsNotEmpty(theme.Items, name);
        }
    }

    [TestMethod]
    public void Load_UnknownName_Throws()
    {
        Assert.ThrowsExactly<KeyNotFoundException>(() => EmbeddedThemes.Load("nosuch"));
    }

    [TestMethod]
    public void Contains_IsCaseSensitive()
    {
        Assert.IsTrue(EmbeddedThemes.Contains("Nord"));
        Assert.IsFalse(EmbeddedThemes.Contains("nord"));
    }

    [TestMethod]
    public void ReadAcknowledgements_NamesEverySourceAndItsLicence()
    {
        string acknowledgements = EmbeddedThemes.ReadAcknowledgements();

        string[] sources =
        [
            "MarkMichos/1337-Scheme", "SchweGELBin/catppuccin-bat-sub", "ArmandPhilippot/coldark-bat",
            "crabique/Nord-plist", "braver/Solarized", "erremauro/TwoDark", "dracula/sublime", "AlexanderEkdahl/github-sublime-theme",
            "subnut/gruvbox-tmTheme", "sonph/onehalf", "jonschlinkert/sublime-monokai-extended", "greggb/sublime-snazzy", "colinta/zenburn",
            "sharkdp/bat",
        ];
        foreach (string source in sources)
        {
            Assert.Contains("https://github.com/" + source + " at ", acknowledgements, source);
        }
    }
}
