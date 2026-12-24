using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The border's and the list's labels as <see cref="FzfFinderComposer"/> draws them, compared with what fzf 0.76.0 drew
/// (<see cref="FzfFinderLabelCaptures"/>): every cell of the two lines that hold them, its grapheme, width and style.
/// </summary>
[TestClass]
public sealed class FzfFinderComposerTests
{
    private const string TabbedLabel = "A\tBC\tD";
    private const string ColouredLabel = "\u001b[1;31mRED\u001b[0m\tX";
    private const int BorderLabelRow = 0;
    private const int ListLabelRow = 1;

    private static readonly TerminalSize Screen = new(30, 10);

    [TestMethod]
    public void Compose_LabelsWithTabsAtTabstopFour_MatchFzfScreen() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.TabsAtTabstopFour, TabbedLabel, noColor: null, "--tabstop=4");

    [TestMethod]
    public void Compose_LabelsWithTabsAtTheDefaultTabstop_MatchFzfScreen() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.TabsAtTheDefaultTabstop, TabbedLabel, noColor: null);

    [TestMethod]
    public void Compose_LabelsWithAWideCharacterAfterATab_MatchFzfScreen() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.WideCharacterAfterATab, "A\t漢\tB", noColor: null, "--tabstop=4");

    [TestMethod]
    public void Compose_ColouredLabels_MatchFzfScreen() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.Coloured, ColouredLabel, noColor: null);

    [TestMethod]
    public void Compose_ColouredLabelsUnderTheNoColorOption_KeepOnlyTheirAttributes() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.ColouredWithoutColor, ColouredLabel, noColor: null, "--no-color");

    [TestMethod]
    public void Compose_ColouredLabelsUnderTheNoColorVariable_KeepOnlyTheirAttributes() =>
        AssertLabelsMatch(FzfFinderLabelCaptures.ColouredWithoutColor, ColouredLabel, noColor: "1");

    private static void AssertLabelsMatch(ReadOnlySpan<byte> capture, string label, string? noColor, params string[] arguments)
    {
        AnsiScreen terminal = new(Screen);
        terminal.Write(capture);
        ScreenFrame measured = terminal.Frame;

        ScreenFrame composed = Composed(noColor, ["--border", "--border-label=" + label, "--list-border", "--list-label=" + label, .. arguments]);

        foreach (int row in new[] { BorderLabelRow, ListLabelRow })
        {
            for (int column = 0; column < Screen.Columns; column++)
            {
                Assert.AreEqual(measured[row, column], composed[row, column], $"row {row}, column {column}\nfzf:\n{measured}\nsnip:\n{composed}");
            }
        }
    }

    private static ScreenFrame Composed(string? noColor, string[] arguments)
    {
        FzfFinderRequest request = new(FinderRun.OptionsOf(arguments), new ObservedTerminal(Screen), new ScriptedCandidates(), Stream.Null)
        {
            ReadEnvironmentVariable = name => name == "NO_COLOR" ? noColor : null,
            IsWindows = false,
        };
        FzfFinderLook look = FzfFinderLook.From(request.Options, request);
        FzfFinderView view = new(new FzfInputView(string.Empty, 0), new FzfInfoView(0, 0), new FzfAdvancedListView([], -1), new FzfHeaderView([], []), ShowsCursor: true);
        return new FzfFinderComposer(new ManualClock()).Compose(Screen, FzfScreenLayout.Compute(Screen, look.Layout), look, view).Frame;
    }
}
