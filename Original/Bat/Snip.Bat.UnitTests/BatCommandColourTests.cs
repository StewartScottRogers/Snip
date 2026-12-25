using Snip.Bat.Decorations.Changes;
using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat;

/// <summary>Colour output (<c>-f</c> and <c>--color=always</c>), measured with the pinned bat 0.27.0 (Windows x64) with
/// <c>COLORTERM</c> set to <c>truecolor</c> and unset, 2026-12-22.</summary>
public sealed partial class BatCommandTests
{
    private const string TrueColourText = "\u001b[38;2;248;248;242m";
    private const string TrueColourGutter = "\u001b[38;2;131;148;150m";
    private const string Reset = "\u001b[0m";

    [TestMethod]
    [DataRow("truecolor", "38;2;248;248;242")]
    [DataRow("24bit", "38;2;248;248;242")]
    [DataRow(null, "38;5;231")]
    public void Run_ColouredPlainStyle_PaintsEachLine(string? colorTerm, string text)
    {
        BatRunResult result = Coloured(colorTerm).Run("-f", "--style=plain", "-l", "rust", "a.txt");

        Assert.AreEqual(new BatRunResult(0, $"\u001b[{text}ma\u001b[0m\n\u001b[{text}mb\u001b[0m\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ColouredWithANulInFileName_ColoursByItsExtension()
    {
        BatTestSystem system = Coloured("truecolor");
        system.Files["r.txt"] = "fn main() {}\n"u8.ToArray();

        BatRunResult named = system.Run("-f", "--style=plain", "--file-name=x\0y.rs", "r.txt");

        Assert.AreEqual(system.Run("-f", "--style=plain", "--language=rust", "r.txt"), named);
        Assert.AreNotEqual(system.Run("-f", "--style=plain", "r.txt"), named);
    }

    [TestMethod]
    [DataRow("truecolor", "38;2;131;148;150", "38;2;248;248;242")]
    [DataRow(null, "38;5;246", "38;5;231")]
    public void Run_Coloured_PaintsTheGridNumbersAndHeader(string? colorTerm, string gutter, string text)
    {
        BatRunResult result = Coloured(colorTerm).Run("-f", "a.txt");

        Assert.AreEqual(new BatRunResult(0, FullOutput(gutter, $"\u001b[{text}ma\u001b[0m", text), string.Empty), result);
    }

    [TestMethod]
    [DataRow("truecolor", "38;2;131;148;150", "38;2;248;248;242", "48;2;51;51;51")]
    [DataRow(null, "38;5;246", "38;5;231", "48;5;236")]
    public void Run_ColouredWithAHighlightedLine_FillsItsBackgroundToTheWidth(string? colorTerm, string gutter, string text, string background)
    {
        BatRunResult result = Coloured(colorTerm).Run("-f", "-H", "1", "a.txt");

        string marked = $"\u001b[{background};{text}ma\u001b[0m\u001b[{background}m{new string(' ', 72)}\u001b[0m";
        Assert.AreEqual(new BatRunResult(0, FullOutput(gutter, marked, text), string.Empty), result);
    }

    [TestMethod]
    public void Run_HighlightedLineInTheAnsiTheme_IsUnderlined()
    {
        BatRunResult result = Coloured(null).Run("-f", "--theme=ansi", "-H", "1", "--style=numbers", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 \u001b[4ma\n\u001b[24m   2 b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ColourAlways_ColoursWithoutDecorating()
    {
        BatRunResult result = Coloured("truecolor").Run("--color=always", "a.txt");

        Assert.AreEqual(new BatRunResult(0, $"{TrueColourText}a{Reset}\n{TrueColourText}b{Reset}\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ColouredThemeWithoutAGutterColour_UsesBatsOwn()
    {
        BatRunResult result = Coloured("truecolor").Run("-f", "--theme=Dracula", "--style=numbers", "-r", "1", "a.txt");

        StringAssert.StartsWith(result.Output, "\u001b[38;5;238m   1\u001b[0m ");
    }

    [TestMethod]
    public void Run_ColouredChanges_PaintsTheMarkers()
    {
        BatTestSystem system = Coloured("truecolor");
        system.Changes["a.txt"] = new Dictionary<int, LineChange> { [2] = LineChange.Modified };

        BatRunResult result = system.Run("-f", "--style=changes,numbers", "a.txt");

        Assert.AreEqual(
            $"{TrueColourGutter}   1{Reset}   {TrueColourText}a{Reset}\n{TrueColourGutter}   2{Reset} \u001b[33m~{Reset} {TrueColourText}b{Reset}\n",
            result.Output);
    }

    [TestMethod]
    public void Run_ColouredWithoutChanges_LeavesTheChangesColumnOut()
    {
        BatRunResult result = Coloured("truecolor").Run("-f", "--style=changes", "-r", "1", "a.txt");

        Assert.AreEqual($"{TrueColourText}a{Reset}\n", result.Output);
    }

    [TestMethod]
    public void Run_ColouredEscapeSequence_IsPassedThrough()
    {
        BatTestSystem system = Coloured("truecolor");
        system.Files["esc.txt"] = "\u001b[31mred\n"u8.ToArray();

        BatRunResult result = system.Run("-f", "--style=plain", "esc.txt");

        StringAssert.StartsWith(result.Output, "\u001b[31m" + TrueColourText);
    }

    [TestMethod]
    public void Run_ColouredManualPage_RemovesOverstriking()
    {
        BatTestSystem system = Coloured("truecolor");
        system.Files["page"] = "x\bxab_\bc\n"u8.ToArray();

        BatRunResult result = system.Run("-f", "--style=plain", "-l", "man", "page");

        Assert.AreEqual($"{TrueColourText}xabc{Reset}\n", result.Output);
    }

    [TestMethod]
    public void Run_ColouredWithARange_KeepsTheHighlightersStateOverTheLinesBefore()
    {
        BatTestSystem system = Coloured("truecolor");
        system.Files["a.rs"] = "/* a\nb */\n"u8.ToArray();

        BatRunResult result = system.Run("-f", "--style=plain", "-r", "2", "a.rs");

        StringAssert.StartsWith(result.Output, "\u001b[38;2;117;113;94mb ");
    }

    [TestMethod]
    public void Run_ColouredLineOver16KiB_IsNotHighlighted()
    {
        BatTestSystem system = Coloured("truecolor");
        string longLine = "fn " + new string('x', 16 * 1024) + "\n";
        system.Files["a.rs"] = System.Text.Encoding.UTF8.GetBytes(longLine);

        BatRunResult result = system.Run("-f", "--style=plain", "a.rs");

        Assert.AreEqual(TrueColourText + longLine.TrimEnd() + Reset + "\n", result.Output);
    }

    [TestMethod]
    [DataRow("--color=always")]
    [DataRow("-f")]
    public void Run_UnknownThemeInColour_WarnsForEachInputAndUsesTheDefault(string option)
    {
        BatRunResult result = Coloured("truecolor").Run(option, "--theme=nosuch", "--style=plain", "a.txt", "q.txt");

        string warning = BatRunResult.WarningPrefix + "Unknown theme 'nosuch', using default.\n";
        Assert.AreEqual(new BatRunResult(0, $"{TrueColourText}a{Reset}\n{TrueColourText}b{Reset}\n{TrueColourText}q{Reset}", warning + warning), result);
    }

    // As the pinned bat does for the name nosuch by the same routes: a dark or light theme that is not in use is never looked up.
    [TestMethod]
    [DataRow("--theme=DarkNeon", null, null, true)]
    [DataRow("--theme=dark --theme-dark=DarkNeon", null, null, true)]
    [DataRow("--theme-dark=DarkNeon", null, null, false)]
    [DataRow("--theme=light --theme-light=DarkNeon", null, null, true)]
    [DataRow("--theme-light=DarkNeon", null, null, false)]
    [DataRow("", "BAT_THEME", null, true)]
    [DataRow("--theme=dark", "BAT_THEME_DARK", null, true)]
    [DataRow("--theme=light", "BAT_THEME_LIGHT", null, true)]
    [DataRow("", null, "--theme=DarkNeon\n", true)]
    [DataRow("", null, "--theme=dark\n--theme-dark=DarkNeon\n", true)]
    [DataRow("", null, "--theme=light\n--theme-light=DarkNeon\n", true)]
    public void Run_DarkNeonInColour_IsAnUnknownTheme(string options, string? variable, string? configFile, bool warns)
    {
        BatTestSystem system = Coloured("truecolor");
        if (variable is not null)
        {
            system.Variables[variable] = "DarkNeon";
        }

        if (configFile is not null)
        {
            system.TextFiles[Path.Combine("/config/bat", "config")] = configFile;
        }

        BatRunResult result = system.Run([.. options.Split(' ', StringSplitOptions.RemoveEmptyEntries), "-f", "--style=plain", "a.txt"]);

        string warning = warns ? BatRunResult.WarningPrefix + "Unknown theme 'DarkNeon', using default.\n" : string.Empty;
        Assert.AreEqual(new BatRunResult(0, $"{TrueColourText}a{Reset}\n{TrueColourText}b{Reset}\n", warning), result);
    }

    [TestMethod]
    [DataRow("a.fs")]
    [DataRow(".boto")]
    public void Run_ColouredFileOfASyntaxNotBundled_PrintsItAsPlainText(string name)
    {
        BatTestSystem system = Coloured("truecolor");
        system.Files[name] = "let x\n"u8.ToArray();

        BatRunResult result = system.Run("-f", "--style=plain", name);

        Assert.AreEqual(new BatRunResult(0, $"{TrueColourText}let x{Reset}\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow(MappingPlatform.Windows)]
    [DataRow(MappingPlatform.Linux)]
    [DataRow(MappingPlatform.MacOS)]
    public void BuiltinRules_EveryRule_NamesABundledSyntax(MappingPlatform platform)
    {
        foreach (SyntaxMappingRule rule in BatAssets.BuiltIn.BuiltinRules(platform, _ => "/h"))
        {
            Assert.IsTrue(rule.SyntaxName is null || BatAssets.BuiltIn.Catalogue.FindByToken(rule.SyntaxName) is not null, rule.SyntaxName);
        }
    }

    [TestMethod]
    [DataRow("--help", 21218, "e37b49c5c0310585a64a4bada73da6b115f53e2f5bdaa6777db27ab538acae94")]
    [DataRow("-h", 7084, "368fd587903f2fa44e6dca7c62a152c177b0e28bcc841a016cce7a5f69471bc2")]
    public void Run_HelpInColour_PrintsBatsHelpIn24BitColourWhateverColorterm(string option, int length, string sha256)
    {
        BatRunResult result = Coloured(null).Run("--paging=never", "--color=always", option);

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Error);
        AssertMeasured(result.Output, length, sha256);
    }

    [TestMethod]
    public void Run_HelpWithForceColorization_IsNotColoured()
    {
        BatRunResult result = Coloured(null).Run("-f", "--help");

        Assert.DoesNotContain("\u001b", result.Output);
    }

    [TestMethod]
    public void Run_HelpWithAnUnknownTheme_WarnsAsBatDoes()
    {
        BatRunResult result = Coloured(null).Run("--paging=never", "--theme=nosuch", "--help");

        Assert.AreEqual(BatRunResult.WarningPrefix + "Unknown theme 'nosuch', using default.\n", result.Error);
        StringAssert.StartsWith(result.Output, "A cat(1) clone with syntax highlighting and Git integration.\n");
    }

    // bat names its own config directory, which the measured hash replaces by DIR; its Windows build's sample ends lines in CRLF.
    // DarkNeon's name and sample are cut from the measured output (ADR-0271).
    [TestMethod]
    public void Run_ListThemesInColour_ShowsTheSampleInEachTheme()
    {
        BatTestSystem system = new() { Windows = true };
        system.Variables["COLORTERM"] = "truecolor";

        BatRunResult result = system.Run("--color=always", "--list-themes");

        Assert.AreEqual(0, result.ExitCode);
        AssertMeasured(result.Output.Replace(Path.Combine("/config/bat", "themes"), "DIR", StringComparison.Ordinal), 29446, "c74541727a29325cc4a7704747cdc28a16c9c1fa16b8699d1f5cf744c827d16e");
    }

    private static BatTestSystem Coloured(string? colorTerm)
    {
        BatTestSystem system = new();
        if (colorTerm is not null)
        {
            system.Variables["COLORTERM"] = colorTerm;
        }

        return system;
    }

    // a.txt in the default style: the first line's text as given, the second's in the text colour.
    private static string FullOutput(string gutter, string firstLine, string text)
    {
        string border = Gutter("│");
        return Gutter(BatRunResult.GridLine(5, '┬', 80).TrimEnd()) + "\n     " + Gutter("│ ") + "File: \u001b[1ma.txt\u001b[0m\n"
            + Gutter(BatRunResult.GridLine(5, '┼', 80).TrimEnd()) + "\n"
            + $"{Gutter("   1")} {border} {firstLine}\n{Gutter("   2")} {border} \u001b[{text}mb\u001b[0m\n"
            + Gutter(BatRunResult.GridLine(5, '┴', 80).TrimEnd()) + "\n";

        string Gutter(string piece) => $"\u001b[{gutter}m{piece}\u001b[0m";
    }
}
