using Snip.Bat.ColourSchemes;
using Snip.Bat.Pager;
using Snip.SideEffects;

namespace Snip.Bat;

/// <summary>What <c>snip view</c> chooses by itself when standard output is a terminal. Each choice was measured on 2026-12-23
/// with the pinned bat 0.27.0 (Linux x64) in a pseudo-terminal 40 columns wide (Bat.md, ADR-0319).</summary>
[TestClass]
public sealed class BatCommandTerminalTests
{
    private const string QuitsIfOneScreen = "LESSCHARSET=UTF-8 /bin/less [-R] [-F] [-K]";
    private const string Pages = "LESSCHARSET=UTF-8 /bin/less [-R] [-K]";
    private const string White = "\u001b[38;5;231m";
    private const string Reset = "\u001b[0m";

    [TestMethod]
    [DataRow("a.txt", QuitsIfOneScreen)]
    [DataRow("-p a.txt", QuitsIfOneScreen)]
    [DataRow("--paging=auto a.txt", QuitsIfOneScreen)]
    [DataRow("a.txt q.txt", QuitsIfOneScreen)]
    [DataRow("--color=never --decorations=never --style=plain a.txt", QuitsIfOneScreen)]
    [DataRow("-S a.txt", "LESSCHARSET=UTF-8 /bin/less [-R] [-F] [-S] [-K]")]
    [DataRow("--paging=always a.txt", Pages)]
    [DataRow("-pp --paging=always a.txt", Pages)]
    [DataRow("-pp a.txt", null)]
    [DataRow("-p -p a.txt", null)]
    [DataRow("-P a.txt", null)]
    [DataRow("--paging=never a.txt", null)]
    [DataRow("--paging=always -pp a.txt", null)]
    [DataRow("missing.txt", null)]
    [DataRow("--list-themes", QuitsIfOneScreen)]
    [DataRow("-L", QuitsIfOneScreen)]
    public void Run_AtATerminal_PagesAsBatDoes(string arguments, string? expected)
    {
        BatTestSystem system = AtTerminal();

        _ = system.Run(arguments.Split(' '));

        CollectionAssert.AreEqual(expected is null ? Array.Empty<string>() : [expected], system.Pagers.Started);
    }

    [TestMethod]
    [DataRow("", false, true)]
    [DataRow("", true, false)]
    [DataRow("-", true, false)]
    [DataRow("a.txt -", true, false)]
    [DataRow("a.txt", true, true)]
    [DataRow("-L", true, false)]
    [DataRow("--list-themes", true, true)]
    [DataRow("--paging=always", true, true)]
    public void Run_AtATerminal_DoesNotPageWhatIsTyped(string arguments, bool inputIsTerminal, bool pages)
    {
        BatTestSystem system = AtTerminal(new FakeBatTerminal { InputIsTerminal = inputIsTerminal });

        _ = system.Run(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.HasCount(pages ? 1 : 0, system.Pagers.Started);
    }

    [TestMethod]
    [DataRow("-pp", null, true)]
    [DataRow("-pp", "", true)]
    [DataRow("-pp", "1", false)]
    [DataRow("-pp --color=auto", "1", false)]
    [DataRow("-pp --color=always", "1", true)]
    [DataRow("-pp -f", "1", true)]
    [DataRow("-pp --color=never", null, false)]
    [DataRow("-pp --decorations=never", null, true)]
    public void Run_AtATerminal_ColoursUnlessNoColorIsSet(string arguments, string? noColour, bool coloured)
    {
        BatTestSystem system = AtTerminal();
        if (noColour is not null)
        {
            system.Variables["NO_COLOR"] = noColour;
        }

        BatRunResult result = system.Run([.. arguments.Split(' '), "a.txt"]);

        string expected = coloured ? $"{White}a{Reset}\n{White}b{Reset}\n" : "a\nb\n";
        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow("dumb", null, White)]
    [DataRow("xterm", "truecolor", "\u001b[38;2;248;248;242m")]
    [DataRow("dumb", "24bit", "\u001b[38;2;248;248;242m")]
    [DataRow("xterm", "256color", White)]
    public void Run_AtATerminal_TakesOnlyTheColourDepthFromColorterm(string term, string? colourTerm, string expected)
    {
        BatTestSystem system = AtTerminal();
        system.Variables["TERM"] = term;
        if (colourTerm is not null)
        {
            system.Variables["COLORTERM"] = colourTerm;
        }

        Assert.AreEqual($"{expected}q{Reset}\n", system.Run("-P", "-p", "q.txt").Output.TrimEnd('\n') + "\n");
    }

    [TestMethod]
    public void Run_AFileAtATerminal_DrawsTheGridHeaderAndNumbersToItsWidth()
    {
        BatRunResult result = AtTerminal().Run("-P", "--color=never", "a.txt");

        Assert.AreEqual(new BatRunResult(0, Grid("     │ File: a.txt\n", "   1 │ a\n   2 │ b\n"), string.Empty), result);
    }

    [TestMethod]
    [DataRow("-n")]
    [DataRow("-b")]
    public void Run_NumberOptionInTheConfigFileAtATerminal_NumbersTheLines(string configured)
    {
        BatTestSystem system = AtTerminal();
        system.Variables["BAT_CONFIG_PATH"] = "user.conf";
        system.TextFiles["user.conf"] = configured;

        BatRunResult result = system.Run("-P", "--color=never", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   2 b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_StandardInputAtATerminal_IsShownAsAFile()
    {
        BatTestSystem system = new() { StandardInput = "a\n", Pagers = new FakePagerProcesses { OutputIsTerminal = true } };

        BatRunResult result = system.Run("--color=never");

        Assert.AreEqual(new BatRunResult(0, "<" + Grid("     │ STDIN\n", "   1 │ a\n") + ">", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--style=auto", "   1 │ q\n")]
    [DataRow("--style=numbers", "   1 q\n")]
    [DataRow("--style=plain", "q\n")]
    [DataRow("--decorations=never", "q\n")]
    [DataRow("-n", "   1 q\n")]
    [DataRow("-p", "q\n")]
    [DataRow("--style=-header,-grid", "   1 q\n")]
    public void Run_StyleGivenAtATerminal_DrawsThoseComponents(string option, string line)
    {
        BatTestSystem system = AtTerminal();
        system.Files["q.txt"] = "q\n"u8.ToArray();

        BatRunResult result = system.Run("-P", "--color=never", option, "q.txt");

        StringAssert.Contains(result.Output, line);
        Assert.AreEqual(option == "--style=auto", result.Output.Contains("File: q.txt", StringComparison.Ordinal));
        Assert.AreEqual(option == "--style=auto", result.Output.Contains('┬', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("--style=numbers", "   1 one two three four five six seven e\n     ight nine\n")]
    [DataRow("--style=numbers --wrap=word", "   1 one two three four five six seven\n     eight nine\n")]
    [DataRow("--style=numbers --wrap=never", "   1 one two three four five six seven eight nine\n")]
    [DataRow("--style=numbers -S", "   1 one two three four five six seven eight nine\n")]
    [DataRow("-p", "one two three four five six seven eight nine\n")]
    [DataRow("-p --terminal-width=20", "one two three four f\nive six seven eight \nnine\n")]
    [DataRow("-p --terminal-width=-20", "one two three four f\nive six seven eight \nnine\n")]
    [DataRow("-p --terminal-width=+40000", "one two three four five six seven eight nine\n")]
    public void Run_LongLineAtATerminal_WrapsUnlessPlain(string arguments, string expected)
    {
        BatTestSystem system = AtTerminal();
        system.Files["wide.txt"] = "one two three four five six seven eight nine\n"u8.ToArray();

        BatRunResult result = system.Run(["-P", "--color=never", .. arguments.Split(' '), "wide.txt"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow(null, false, 80)]
    [DataRow(0, false, 80)]
    [DataRow(0, true, 79)]
    [DataRow(-1, false, 80)]
    [DataRow(12, false, 12)]
    [DataRow(200, true, 200)]
    public void Run_AtATerminal_LaysOutToItsWidthOrToTheOneBatAssumes(int? told, bool windows, int expected)
    {
        BatTestSystem system = AtTerminal(new FakeBatTerminal { OutputWidth = told }, windows);

        BatRunResult result = system.Run("-P", "--color=never", "--style=grid,numbers", "a.txt");

        StringAssert.StartsWith(result.Output, BatRunResult.GridLine(5, '┬', expected));
    }

    [TestMethod]
    [DataRow(1, "─\nF\ni\nl\ne\n:\n \nq\n─\nq\n─\n")]
    [DataRow(5, "─────\nFile:\n q\n─────\nq\n─────\n")]
    public void Run_AtAVeryNarrowTerminal_DropsThePanel(int width, string expected)
    {
        BatTestSystem system = AtTerminal(new FakeBatTerminal { OutputWidth = width });
        system.Files["q"] = "q\n"u8.ToArray();

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), system.Run("-P", "--color=never", "q"));
    }

    [TestMethod]
    [DataRow("-pp", "a\tb\n")]
    [DataRow("-p", "a   b\n")]
    [DataRow("-p -P", "a\tb\n")]
    [DataRow("-pp --tabs=2", "a b\n")]
    public void Run_PlainAtATerminal_KeepsTabsOnlyWhenNothingPages(string arguments, string expected)
    {
        BatTestSystem system = AtTerminal();
        system.Files["t.txt"] = "a\tb\n"u8.ToArray();

        StringAssert.Contains(system.Run([.. arguments.Split(' '), "--color=never", "t.txt"]).Output, expected);
    }

    [TestMethod]
    public void Run_ConfigFileAtATerminal_ChangesOnlyWhatItSets()
    {
        BatTestSystem system = AtTerminal();
        system.Variables["BAT_CONFIG_PATH"] = "bat.conf";
        system.TextFiles["bat.conf"] = "--color=never\n--paging=never\n";

        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(new BatRunResult(0, Grid("     │ File: a.txt\n", "   1 │ a\n   2 │ b\n"), string.Empty), result);
    }

    // Escapes in what a file holds reach the terminal, as from cat (bat writes a colour twice); a name's do not.
    [TestMethod]
    [DataRow("-pp", "\u001b[31m\u001b[31mx\u0007\n")]
    [DataRow("-pp --sanitize=auto", "\uFFFD[31mx\uFFFD\n")]
    [DataRow("-pp -A", "␛[31mx␇␊\n")]
    public void Run_ControlCharactersAtATerminal_PassThroughUnlessAskedNotTo(string arguments, string expected)
    {
        BatTestSystem system = AtTerminal();
        system.Files["esc.txt"] = "\u001b[31mx\u0007\n"u8.ToArray();

        BatRunResult result = system.Run([.. arguments.Split(' '), "--color=never", "esc.txt"]);

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow("never", "\u0007")]
    [DataRow("auto", "\u0007")]
    [DataRow("always", "\uFFFD")]
    public void Run_SanitizeWhenPiped_ReplacesOnlyWhenAlwaysAskedTo(string sanitize, string bell)
    {
        BatTestSystem system = new();
        system.Files["esc.txt"] = "x\u0007\n"u8.ToArray();

        BatRunResult result = system.Run("--decorations=always", "--style=numbers", "--sanitize=" + sanitize, "esc.txt");

        Assert.AreEqual(new BatRunResult(0, $"   1 x{bell}\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ControlCharactersInAName_AreMadeVisible()
    {
        BatTestSystem system = AtTerminal();
        system.Files["n\u001b[31mx\u0007.txt"] = "q\n"u8.ToArray();

        BatRunResult named = system.Run("-P", "--color=never", "n\u001b[31mx\u0007.txt");
        BatRunResult given = system.Run("-P", "--color=never", "--file-name=\u001b]0;x\u0007", "a.txt");

        StringAssert.Contains(named.Output, "File: n^[[31mx^G.txt\n");
        StringAssert.Contains(given.Output, "File: ^[]0;x^G\n");
    }

    [TestMethod]
    [DataRow("-P", "     │ File: b.bin   <BINARY>\n")]
    [DataRow("-pp", BatRunResult.WarningPrefix + "Binary content from file 'b.bin' will not be printed to the terminal (but will be present if the output of 'bat' is piped). You can use 'bat -A' to show the binary file contents.\n")]
    public void Run_BinaryFileAtATerminal_HoldsItsContentBack(string option, string expected)
    {
        BatRunResult result = AtTerminal().Run(option, "--color=never", "b.bin");

        StringAssert.Contains(result.Output, expected);
        Assert.IsFalse(result.Output.Contains('\0', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("-h", null, true)]
    [DataRow("-h", "1", true)]
    [DataRow("-h --color=never", null, false)]
    public void Run_HelpAtATerminal_IsColouredWhateverNoColorSays(string arguments, string? noColour, bool coloured)
    {
        BatTestSystem system = AtTerminal();
        if (noColour is not null)
        {
            system.Variables["NO_COLOR"] = noColour;
        }

        BatRunResult result = system.Run(arguments.Split(' '));

        StringAssert.StartsWith(result.Output, coloured ? "<\u001b[38;2;248;248;242mA cat(1) clone" : "<A cat(1) clone");
        CollectionAssert.AreEqual(new[] { QuitsIfOneScreen }, system.Pagers.Started);
    }

    [TestMethod]
    public void Run_NoPagerInstalled_WarnsAndPrintsToTheTerminal()
    {
        BatTestSystem system = AtTerminal();
        system.Pagers.Programs.Clear();

        BatRunResult result = system.Run("-p", "--color=never", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", BatRunResult.WarningPrefix + "Pager 'less' not found, outputting to stdout instead\n"), result);
    }

    [TestMethod]
    public void Run_PagerOnlyInTheCurrentDirectoryOfWindows_IsNotStarted()
    {
        BatTestSystem system = AtTerminal(windows: true);
        system.Variables["PATH"] = @"C:\tools";
        system.Pagers.Programs.UnionWith(["less", "less.exe", @".\less.exe", Path.Combine(BatTestSystem.CurrentDirectory, "less.exe")]);

        BatRunResult result = system.Run("a.txt");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(BatRunResult.WarningPrefix + "Pager 'less' not found, outputting to stdout instead\n", result.Error);
        Assert.IsEmpty(system.Pagers.Started);
    }

    [TestMethod]
    public void Run_PagerQuitsEarlyAtATerminal_EndsWithoutAnError()
    {
        BatTestSystem system = new() { Pagers = new FakePagerProcesses { OutputIsTerminal = true, QuitsAtOnce = true } };

        Assert.AreEqual(new BatRunResult(0, "<>", string.Empty), system.Run("a.txt"));
    }

    [TestMethod]
    public void Run_WhereProgramsAreRefused_PrintsToTheTerminalAndStartsNothing()
    {
        BatTestSystem system = AtTerminal();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        BatRunResult result = system.Run("-p", "--color=never", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
        Assert.IsEmpty(system.Pagers.Started);
        Assert.IsEmpty(system.Pagers.AskedForVersion);
        Assert.IsNull(scope.FirstRefusal);
    }

    [TestMethod]
    public void Run_BuiltinPagerFromTheEnvironmentAtATerminal_CannotBeOpenedAndPrintsNothing()
    {
        BatTestSystem system = new()
        {
            Pagers = new FakePagerProcesses { OutputIsTerminal = true },
            Terminal = new FakeBatTerminal { OpenFailure = new IOException() },
        };
        system.Variables["BAT_PAGER"] = "builtin";

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), system.Run("a.txt"));
        Assert.AreNotEqual(string.Empty, system.Run("-P", "a.txt").Output);
    }

    // What is written to the console itself is the executable's to see to (ADR-0450).
    [TestMethod]
    [DataRow("a.txt", true)]
    [DataRow("--paging=always a.txt", true)]
    [DataRow("--list-themes", true)]
    [DataRow("--help", true)]
    [DataRow("--color=never a.txt", false)]
    [DataRow("--color=never --set-terminal-title a.txt", true)]
    [DataRow("-pp a.txt", false)]
    public void Run_AtATerminal_MakesTheConsoleActOnAPagersColoursAndTheTitle(string arguments, bool expected)
    {
        BatTestSystem system = AtTerminal();

        _ = system.Run(arguments.Split(' '));

        Assert.AreEqual(expected, system.Terminal.EscapesEnabled);
    }

    [TestMethod]
    public void Run_NoPagerFound_LeavesTheConsoleToTheExecutable()
    {
        BatTestSystem system = AtTerminal();

        _ = system.Run("--pager=nosuchpager", "a.txt");

        Assert.IsFalse(system.Terminal.EscapesEnabled);
    }

    private static BatTestSystem AtTerminal(FakeBatTerminal? terminal = null, bool windows = false) => new()
    {
        Terminal = terminal ?? new FakeBatTerminal(),
        Windows = windows,
        Pagers = new FakePagerProcesses { OutputIsTerminal = true },
    };

    private static string Grid(string header, string lines) =>
        BatRunResult.GridLine(5, '┬', 40) + header + BatRunResult.GridLine(5, '┼', 40) + lines + BatRunResult.GridLine(5, '┴', 40);
}
