namespace Snip.Fzf.Options;

/// <summary>The checks made once every option is read, each message measured on the pinned fzf 0.76.0 (exit code 2).</summary>
[TestClass]
public sealed class FzfCombinedOptionChecksTests
{
    private const string Margin = "adaptive height is not compatible with top/bottom percent margin";
    private const string Padding = "adaptive height is not compatible with top/bottom percent padding";
    private const string Nth = "only ANSI attributes are allowed for 'nth' (regular, bold, underline, reverse, dim, italic, strikethrough)";
    private const string Inline = "inline border is only supported for --header-border, --header-lines-border, and --footer-border";
    private const string InlineHeader = "--header-border=inline requires --header-lines-border to be inline or unset";
    private const string ScrollbarCount = "--scrollbar should be given one or two characters";
    private const string ScrollbarWidth = "scrollbar display width should be 1";

    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), path => path is "src" or "docs");

    [TestMethod]
    [DataRow("\"\\t\"", "a\t")]
    [DataRow("\"\\x1b\"", "\u001b")]
    [DataRow("\"\\x7f\"", "\u007f")]
    [DataRow("\"\\x01\"", "\u0001")]
    [DataRow("\"\\a\"", "\u0007")]
    [DataRow("\"\\r\"", "a\r")]
    [DataRow("\"\\u0085\"", "\u0085")]
    [DataRow("\"\\u00ad\"", "\u00ad")]
    [DataRow("\"\\u200b\"", "\u200b")]
    [DataRow("\"\\u2028\"", "\u2028")]
    [DataRow("\"\\u2029\"", "\u2029")]
    [DataRow("\"\\U000e0001\"", "\U000E0001")]
    [DataRow("\"\u0301\"", "\u0301")]
    [DataRow("\"\u20dd\"", "\u20dd")]
    public void Parse_SpinnerFrameWithoutWidth_IsQuotedAsGoDoes(string quoted, string spinner)
    {
        FzfOptionsParseResult result = Parse($"--spinner={spinner}");

        Assert.AreEqual($"invalid spinner character: {quoted}", result.ErrorMessage);
    }

    [TestMethod]
    [DataRow(ScrollbarCount, "--scrollbar=abc")]
    [DataRow(ScrollbarCount, "--scrollbar", "abc")]
    [DataRow(ScrollbarCount, "--scrollbar=中中中")]
    [DataRow(ScrollbarCount, "--no-scrollbar", "--scrollbar=abc")]
    [DataRow(ScrollbarCount, "--style=full", "--scrollbar=a\u0301b")]
    [DataRow(ScrollbarWidth, "--scrollbar=a中")]
    [DataRow(ScrollbarWidth, "--scrollbar=中")]
    [DataRow(ScrollbarWidth, "--scrollbar=a\u0301")]
    [DataRow(Margin, "--height=~40%", "--margin=1%")]
    [DataRow(Margin, "--height=~40%", "--margin=0%,1")]
    [DataRow(Margin, "--margin=0,0,1%", "--height=~40%")]
    [DataRow(Margin, "--height=~40%", "--margin=1%", "--padding=1%")]
    [DataRow(Margin, "--tmux", "--height=~40%", "--margin=1%")]
    [DataRow(Margin, "--height=~40%", "--margin=1%", "--popup", "--no-popup")]
    [DataRow(Padding, "--height=~40", "--padding=1%")]
    [DataRow(Nth, "--color=nth:1")]
    [DataRow(Nth, "--color=nth:-1")]
    [DataRow(Nth, "--color=nth:#ff0000:bold")]
    [DataRow(Nth, "--color=dark,nth:red")]
    [DataRow(Nth, "--color=nth:red", "--style=full")]
    [DataRow(Nth, "--color=nth:red", "--color=nth:bold")]
    [DataRow(Inline, "--border=inline")]
    [DataRow(Inline, "--list-border=inline")]
    [DataRow(Inline, "--input-border=inline")]
    [DataRow(Inline, "--preview-border=inline")]
    [DataRow(Inline, "--style=full:inline")]
    [DataRow(Inline, "--preview-window=default", "--style=full:inline")]
    [DataRow(Inline, "--style=full:inline", "--no-list-border", "--no-input-border")]
    [DataRow(Inline, "--style=full:inline", "--no-list-border", "--no-input-border", "--no-preview-border", "--border")]
    [DataRow(InlineHeader, "--header-border=inline", "--header-lines-border=sharp")]
    [DataRow(InlineHeader, "--header-border=inline", "--header-lines-border=line")]
    [DataRow(InlineHeader, "--header-border=inline", "--header-lines-border")]
    public void Parse_OptionsThatDoNotGoTogether_GiveFzfMessage(string message, params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.IsNull(result.Options);
        Assert.AreEqual(message, result.ErrorMessage);
    }

    [TestMethod]
    [DataRow("--spinner=a", "--spinner=", "--spinner=a\u0301b", "--spinner=a\u200d", "--spinner=a\n\u200b", "--spinner=\ufe0f", "--spinner=⠋⠙中")]
    [DataRow("--spinner=\u200b", "--no-spinner")]
    [DataRow("--scrollbar=ab")]
    [DataRow("--scrollbar=│█")]
    [DataRow("--scrollbar=\U0001D11Ex")]
    [DataRow("--scrollbar=")]
    [DataRow("--scrollbar=abc", "--no-scrollbar")]
    [DataRow("--scrollbar=abc", "--scrollbar")]
    [DataRow("--scrollbar=abc", "--style=default")]
    [DataRow("--scrollbar=abc", "--style=minimal")]
    [DataRow("--scrollbar=abc", "--style=full")]
    [DataRow("--height=~40%", "--margin=0,1%", "--padding=0,5%")]
    [DataRow("--height=40%", "--margin=1%", "--padding=1%")]
    [DataRow("--height=~40%", "--margin=1%", "--no-height")]
    [DataRow("--height=~40%", "--margin=1%", "--height=10")]
    [DataRow("--height=~40%", "--margin=1%", "--no-margin")]
    [DataRow("--height=~40%", "--margin=1%", "--tmux")]
    [DataRow("--color=nth:regular", "--color=nth:bold:underline")]
    [DataRow("--color=nth:red", "--color")]
    [DataRow("--color=nth:red", "--no-color")]
    [DataRow("--color=nth:red", "+2")]
    [DataRow("--color=nth:red,dark")]
    [DataRow("--header-border=inline", "--header-lines-border=inline", "--footer-border=inline")]
    [DataRow("--header-border=inline", "--header-lines-border=none")]
    [DataRow("--header-border=inline", "--header-lines-border=sharp", "--no-header-lines-border")]
    [DataRow("--border=inline", "--no-border")]
    [DataRow("--preview-border=inline", "--preview-window=border-sharp")]
    [DataRow("--style=full:inline", "--style=default", "--border")]
    [DataRow("--style=full:inline", "--no-list-border", "--no-input-border", "--no-preview-border")]
    [DataRow("--style=full:inline", "--list-border=sharp", "--input-border=sharp", "--preview-window=border-sharp")]
    public void Parse_OptionsThatGoTogether_AreAccepted(params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.IsNull(result.ErrorMessage);
    }

    [TestMethod]
    [DataRow("invalid spinner character: \"\\u200b\"", "--pointer=abc", "--spinner=\u200b")]
    [DataRow("gutter display width should be 1", "--scrollbar=abc", "--gutter=ab")]
    [DataRow(ScrollbarCount, "--height=~4", "--margin=1%", "--scrollbar=abc")]
    [DataRow(Margin, "--color=nth:1", "--height=~4", "--margin=1%")]
    [DataRow(Nth, "--border=inline", "--color=nth:1")]
    [DataRow(Inline, "--header-border=inline", "--header-lines-border=sharp", "--border=inline")]
    public void Parse_TwoBrokenRules_NamesTheOneFzfChecksFirst(string message, params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.AreEqual(message, result.ErrorMessage);
    }

    [TestMethod]
    [DataRow("src\ndocs", "--walker-root=src", "docs")]
    [DataRow("missing\ndocs", "--walker-root=missing", "docs")]
    [DataRow("\ndocs", "--walker-root=", "docs")]
    public void Parse_AttachedWalkerRoot_TakesTheDirectoriesThatFollowToo(string roots, string attached, string following)
    {
        FzfOptions options = Parse(attached, following, "--tac").Options!;

        Assert.AreEqual(roots, options.InteractiveSettings["walker-root"]);
        Assert.IsTrue(options.Tac);
    }

    [TestMethod]
    public void Parse_AttachedWalkerRootBeforeAnArgumentThatIsNoDirectory_LeavesItToBeRead()
    {
        FzfOptionsParseResult result = Parse("--walker-root=src", "missing");

        Assert.AreEqual("unknown option: missing", result.ErrorMessage);
    }
}
