using Snip.Bat.ColourSchemes;
using Snip.Bat.Pager;

namespace Snip.Bat;

/// <summary><c>--theme=auto</c> against terminals that answer, as bat 0.27.0 was measured to do (Bat.md).</summary>
[TestClass]
public sealed class BatCommandColourSchemeTests
{
    private const string Light = "\u001b]10;rgb:0000/0000/0000\u001b\\\u001b]11;rgb:ffff/ffff/ffff\u001b\\\u001b[?61;6c";
    private const string Dark = "\u001b]10;rgb:ffff/ffff/ffff\u001b\\\u001b]11;rgb:0000/0000/0000\u001b\\\u001b[?61;6c";
    private const string OnlyAttributes = "\u001b[?61;6c";
    private const string MarkedLight = "Monokai Extended (default dark)|Monokai Extended Light (default)";
    private const string MarkedDark = "Monokai Extended (default)|Monokai Extended Light (default light)";

    [TestMethod]
    [DataRow(Light, MarkedLight)]
    [DataRow(Dark, MarkedDark)]
    [DataRow(OnlyAttributes, MarkedDark)]
    [DataRow("", MarkedDark)]
    public void Run_ListThemesAutoAlways_MarksTheDefaultForTheTerminalsBackground(string sentBack, string expected)
    {
        FakeBatTerminal terminal = new(sentBack);

        BatRunResult result = System(terminal, outputIsTerminal: false).Run("--theme=auto:always", "--decorations=always", "--list-themes");

        Assert.AreEqual(expected, string.Join('|', result.Output.Split('\n').Where(line => line.Contains("(default", StringComparison.Ordinal))));
        Assert.HasCount(1, terminal.Events.Where(happened => happened.StartsWith("ask", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("--decorations=always --list-themes", true, true)]
    [DataRow("--decorations=always --list-themes", false, false)]
    [DataRow("--theme=auto:always --list-themes", false, false)]
    [DataRow("--theme=auto:always a.txt", true, true)]
    [DataRow("--theme=auto:always --help --paging=never", true, true)]
    [DataRow("--theme=auto:always --help --paging=never --color=always", false, true)]
    [DataRow("--theme=light -f a.txt", true, false)]
    [DataRow("-f a.txt", true, true)]
    [DataRow("a.txt", true, true)]
    [DataRow("a.txt", false, false)]
    public void Run_AsksOnlyWhenTheThemeShows(string arguments, bool outputIsTerminal, bool asks)
    {
        FakeBatTerminal terminal = new(Light);

        _ = System(terminal, outputIsTerminal).Run(arguments.Split(' '));

        Assert.AreEqual(asks, terminal.Events.Count > 0);
    }

    // The bytes the pinned bat wrote to a terminal with a light background.
    [TestMethod]
    [DataRow("--theme=auto", "73;72;62")]
    [DataRow("--theme-light=GitHub", "51;51;51")]
    public void Run_ColouredAtALightTerminal_UsesTheLightTheme(string option, string colour)
    {
        BatTestSystem system = System(new FakeBatTerminal(Light), outputIsTerminal: true);
        system.Variables["COLORTERM"] = "truecolor";

        BatRunResult result = system.Run("-f", "-P", "--style=plain", option, "a.txt");

        Assert.AreEqual(new BatRunResult(0, $"\u001b[38;2;{colour}ma\u001b[0m\n\u001b[38;2;{colour}mb\u001b[0m\n", string.Empty), result);
    }

    private static BatTestSystem System(FakeBatTerminal terminal, bool outputIsTerminal) =>
        new() { Terminal = terminal, Windows = true, Pagers = new FakePagerProcesses { OutputIsTerminal = outputIsTerminal } };
}
