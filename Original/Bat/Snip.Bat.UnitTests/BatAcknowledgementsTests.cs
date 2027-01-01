using System.Reflection;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

[TestClass]
public sealed class BatAcknowledgementsTests
{
    [TestMethod]
    public void Run_Acknowledgements_PrintsTheText()
    {
        Assert.AreEqual(new BatRunResult(0, BatAcknowledgements.Text, string.Empty), new BatTestSystem().Run("--acknowledgements"));
    }

    [TestMethod]
    public void Text_HoldsBatsLicenceFirstThenTheCrates()
    {
        string text = BatAcknowledgements.Text;

        StringAssert.Contains(text, "## bat 0.27.0\n\nCopyright (c) 2018-2023 bat-developers (https://github.com/sharkdp/bat).\n\nPermission is hereby granted");
        string[] crates = [.. text.Split('\n').Where(line => line.StartsWith("## crates/", StringComparison.Ordinal))];
        CollectionAssert.AreEqual(
            new[] { "## crates/bugreport 0.6.0", "## crates/glob 0.3.3", "## crates/minus 5.7.2", "## crates/shell-escape 0.1.5", "## crates/syntect 5.3.0", "## crates/sysinfo 0.33.1", "## crates/terminal-colorsaurus 1.0.3", "## crates/wild 2.2.1", "## crates/xterm-color 1.0.2" },
            crates);
        StringAssert.Contains(text, "Copyright (c) 2024 Tau Gärtli");
        Assert.DoesNotContain("\r", text);
    }

    [TestMethod]
    public void Text_HoldsTheNoticeOfEveryEmbeddedSyntaxAndTheme()
    {
        string text = BatAcknowledgements.Text;

        Assembly syntaxes = typeof(SyntaxCatalogue).Assembly;
        string[] notices = [.. syntaxes.GetManifestResourceNames().Where(name => name.StartsWith("Assets/Acknowledgements/", StringComparison.Ordinal))];
        Assert.IsGreaterThan(80, notices.Length);
        foreach (string notice in notices)
        {
            StringAssert.Contains(text, $"\n\n\n## syntaxes/{notice["Assets/Acknowledgements/".Length..]}\n\n{Read(syntaxes, notice)}\n\n\n");
        }

        StringAssert.EndsWith(text, $"\n\n\n## themes\n\n{Read(typeof(EmbeddedThemes).Assembly, "Snip.Bat.Themes.Assets.Acknowledgements.txt")}\n\n\n");
        foreach (string theme in EmbeddedThemes.Names)
        {
            StringAssert.Contains(text, theme);
        }
    }

    private static string Read(Assembly assembly, string name)
    {
        using StreamReader reader = new(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
