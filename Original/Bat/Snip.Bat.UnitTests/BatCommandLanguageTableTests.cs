namespace Snip.Bat;

/// <summary><c>--list-languages</c> once decorations or colour are on. The outputs are the pinned bat 0.27.0's, measured
/// 2026-12-23.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    public void Run_ListLanguagesDecorated_PrintsBatsLinesForEverySyntaxSnipEmbeds()
    {
        HashSet<string> embedded = [.. BatAssets.BuiltIn.Catalogue.Syntaxes.Select(syntax => syntax.Name)];
        // SystemVerilog keeps the extension bat lists under Verilog, which Snip cannot embed (no licence).
        string measured = MeasuredBatLanguageTable.Text.ReplaceLineEndings("\n") + "\n";
        string expected = string.Concat(LanguagesOf(measured).Where(language => embedded.Contains(language[..25].TrimEnd())))
            .Replace("SystemVerilog             sv, svh, vh\n", "SystemVerilog             sv, v, svh, vh\n", StringComparison.Ordinal);

        BatRunResult result = new BatTestSystem().Run("-L", "--decorations=always", "--terminal-width=80");

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
        Assert.HasCount(172, LanguagesOf(result.Output));
        Assert.HasCount(188, LanguagesOf(measured));
    }

    [TestMethod]
    public void Run_ListLanguagesNumbered_PrintsTheTableWithoutNumbers()
    {
        BatRunResult result = new BatTestSystem().Run("-L", "-n", "--terminal-width=80", "-r", "1:3");

        const string expected = """
            ActionScript              as
            Ada                       adb, ads, gpr
            Apache Conf               envvars, htaccess, HTACCESS, htgroups, HTGROUPS, 

            """;
        Assert.AreEqual(new BatRunResult(0, expected.ReplaceLineEndings("\n"), string.Empty), result);
    }

    [TestMethod]
    public void Run_ListLanguagesColoured_PaintsTheExtensionsGreen()
    {
        BatTestSystem system = new();
        system.Variables["COLORTERM"] = "truecolor";

        BatRunResult result = system.Run("-L", "--color=always", "--terminal-width=40", "-r", "2:3");

        const string text = "\u001b[38;2;248;248;242m";
        const string end = "\u001b[0m";
        const string green = "\u001b[32m";
        string expected = $"{text}Ada                       {end}{green}{text}{green}adb{end}{end}{text}, {end}{green}{text}{green}ads{end}{end}{text}, {end}\n"
            + $"{text}                          {end}{green}{text}{green}gpr{end}{end}\n";
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_ListLanguagesWithANonAsciiGlob_CountsItsUtf8Bytes()
    {
        BatRunResult result = new BatTestSystem().Run("-L", "--decorations=always", "--terminal-width=40", "-m", "*.ééé:Ada", "-r", "2:4");

        string indent = new(' ', 26);
        Assert.AreEqual(new BatRunResult(0, $"Ada                       adb, ads, \n{indent}gpr, \n{indent}*.ééé\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(25)]
    [DataRow(26)]
    [DataRow(27)]
    public void Run_ListLanguagesNarrowerThanTheNames_PutsEachExtensionOnItsOwnLine(int width)
    {
        BatRunResult result = new BatTestSystem().Run("-L", "--decorations=always", $"--terminal-width={width}", "--wrap=never", "-r", "1:6");

        string indent = new(' ', 26);
        string expected = $"ActionScript{new string(' ', 14)}\n{indent}as\nAda{new string(' ', 23)}\n{indent}adb, \n{indent}ads, \n{indent}gpr\n";
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public void Run_ListLanguagesOneColumnWide_WrapsToOneCharacterALine()
    {
        BatRunResult result = new BatTestSystem().Run("-L", "--decorations=always", "--terminal-width=1", "-r", "1:2");

        IEnumerable<char> characters = "ActionScript" + new string(' ', 14 + 26) + "as";
        Assert.AreEqual(new BatRunResult(0, string.Concat(characters.Select(character => character + "\n")), string.Empty), result);
    }

    // Each language's lines: the one with its name, then the indented ones under it.
    private static List<string> LanguagesOf(string table)
    {
        List<string> languages = [];
        foreach (string line in table.TrimEnd('\n').Split('\n'))
        {
            if (line[0] == ' ')
            {
                languages[^1] += line + "\n";
            }
            else
            {
                languages.Add(line + "\n");
            }
        }

        return languages;
    }
}
