using Snip.Fzf.Source.Commands;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The whole screen of the finder on lines that leave <c>--ansi</c> colours open, compared cell by cell with the one fzf 0.76.0
/// drew (<see cref="FzfFinderCarriedColourCaptures"/>).
/// </summary>
[TestClass]
public sealed class FzfFinderCarriedColourTests
{
    private static readonly string[] Lines =
        ["\e[31mred\e[44mblue", "plain", "a\e[0mb", "after", "\e[1;4mbold", "x", "\e[38;2;1;2;3;7mrgb", "y"];

    private static readonly string[] LinesOfFields =
        ["\e[31;44mone two", "three four", "five six", "seven", "eight nine", "ten \e[1;32meleven", "twelve thirteen", "fourteen fifteen"];

    private static readonly string[] LinesOfBlanks = ["\e[41mx y", "a b  ", "c  ", "d \e[0m   ", "e  "];

    [TestMethod]
    public Task RunAsync_WholeLines_MatchFzfScreen() => AssertMatchesAsync(FzfFinderCarriedColourCaptures.WholeLines.ToArray(), Lines, "--ansi");

    [TestMethod]
    public Task RunAsync_Fields_MatchFzfScreen() =>
        AssertMatchesAsync(FzfFinderCarriedColourCaptures.Fields.ToArray(), LinesOfFields, "--ansi", "--with-nth=1..");

    [TestMethod]
    public Task RunAsync_FilledTemplate_MatchesFzfScreen() =>
        AssertMatchesAsync(FzfFinderCarriedColourCaptures.Template.ToArray(), LinesOfFields, "--ansi", "--with-nth={2}-{1}!");

    [TestMethod]
    public Task RunAsync_TrailingBlanksUnderABackground_MatchFzfScreen() =>
        AssertMatchesAsync(FzfFinderCarriedColourCaptures.TrailingBlanks.ToArray(), LinesOfBlanks, "--ansi", "--with-nth=1..");

    [TestMethod]
    public async Task RunAsync_Reload_CarriesTheColourTheOldListLeftOpen()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            FzfCandidates candidates = part.Session.Candidates;
            candidates.BeginReload(keepsItems: false);
            candidates.Apply(new FzfCandidateUpdate([["reloaded"u8.ToArray()]], ReplacesItems: true, EndsCommand: true, FailedCommand: null));
            candidates.Refresh();
            part.Session.Search.SearchAgain();
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["\e[31mred", "end"], ["--ansi"]);
        await run.SeesAsync("2/2");

        run.Press(Keys.F5);
        await run.SeesAsync("reloaded");

        Assert.AreEqual(TerminalColour.FromAnsi(1), run.Terminal.Read(screen => screen.Frame[7, 2].Style.Foreground));
    }

    private static async Task AssertMatchesAsync(byte[] capture, string[] lines, params string[] arguments)
    {
        AnsiScreen fzf = new(new TerminalSize(40, 10));
        fzf.Write(capture);
        ScreenFrame measured = fzf.Frame;

        FinderRun run = FinderRun.Of(lines, arguments);
        await run.SeesAsync([.. Enumerable.Range(0, measured.Size.Rows).Select(row => measured.RowText(row).Trim())]);

        run.Terminal.Read(screen =>
        {
            for (int row = 0; row < measured.Size.Rows; row++)
            {
                for (int column = 0; column < measured.Size.Columns; column++)
                {
                    Assert.AreEqual(measured[row, column], screen.Frame[row, column], $"row {row}, column {column}\nfzf:\n{measured}\nsnip:\n{screen.Frame}");
                }
            }

            return true;
        });
    }
}
