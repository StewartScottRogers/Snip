using System.Globalization;
using System.Text;
using Snip.Conformance.PseudoTerminal;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 on a pseudo-terminal with the <c>--style</c> presets, alone and
/// before and after the options they also set, on a list and a preview that both scroll. Each case compares what
/// <see cref="FzfFinderComparer"/> compares. Linux only: Inconclusive elsewhere and when <c>SNIP_UPSTREAM_FZF</c> is unset.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfStylePresetTests
{
    // 30 lines for the list, and 100 for the preview, which one write to the pipe holds.
    private const string LongPreview = "--preview=seq -f 'row %g ' 100";

    private static readonly byte[] ThirtyCandidates =
        Encoding.ASCII.GetBytes(string.Concat(Enumerable.Range(1, 30).Select(number => string.Create(CultureInfo.InvariantCulture, $"line {number}\n"))));

    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("--style=default")]
    [DataRow("--style=minimal")]
    [DataRow("--style=MINIMAL")]
    [DataRow("--style=full")]
    [DataRow("--style=full:line")]
    [DataRow("--style=full:double")]
    [DataRow("--style=minimal", "--style=default")]
    [DataRow("--style=minimal", "--style=full:sharp")]
    [DataRow("--style=full", "--style=minimal")]
    [DataRow("--style=full:line", "--style=minimal")]
    [DataRow("--separator==", "--scrollbar=xy", "--style=minimal")]
    [DataRow("--separator==", "--scrollbar=xy", "--style=default")]
    [DataRow("--no-separator", "--no-scrollbar", "--style=full:line")]
    [DataRow("--style=minimal", "--separator==")]
    [DataRow("--style=minimal", "--scrollbar=xy")]
    [DataRow("--style=minimal", "--scrollbar")]
    [DataRow("--style=default", "--no-separator")]
    [DataRow("--style=default", "--no-scrollbar")]
    [DataRow("--style=full", "--no-separator")]
    [DataRow("--style=minimal", "--info=inline")]
    [DataRow("--style=minimal", "--info=inline-right")]
    [DataRow("--style=minimal", "--info=hidden")]
    [DataRow("--info=hidden", "--style=minimal")]
    [DataRow("--info=inline:[P]", "--style=full")]
    [DataRow("--info=hidden", "--style=default")]
    [DataRow("--style=full", "--info=inline")]
    [DataRow("--style=full", "--info=hidden")]
    [DataRow("--style=minimal", "--layout=reverse", "--header=top", "--footer=end")]
    [DataRow("--style=minimal", "--layout=reverse-list", "--border")]
    [DataRow("--style=minimal", "--preview-window=up,border-rounded")]
    [DataRow("--style=minimal", "--preview-window=left,info")]
    [DataRow("--style=minimal", "--no-unicode")]
    [DataRow("--style=minimal", "--no-unicode", "--scrollbar")]
    public Task Style_WithAPreview_MatchesFzf(params string[] options) => CompareAsync(new([.. options, LongPreview]), "row 1 ");

    [TestMethod]
    [DataRow("─", "│", "--style=default")]
    [DataRow(" ", " ", "--style=minimal")]
    [DataRow(" ", "x", "--style=minimal", "--scrollbar=x")]
    [DataRow("=", " ", "--style=minimal", "--separator==")]
    [DataRow(" ", " ", "--style=default", "--no-separator", "--no-scrollbar")]
    public async Task Style_WithoutAPreview_LeavesTheSeparatorAndScrollbar_MatchesFzf(string separator, string scrollbar, params string[] options)
    {
        PtyResult fzf = await CompareAsync(new(options), "line 1 ");

        // The counter is on the last row but one, and the bar beside the first candidate.
        Assert.AreEqual((separator, scrollbar), (fzf.FinalFrame[22, 40].Grapheme, fzf.FinalFrame[21, 79].Grapheme));
    }

    [TestMethod]
    [DataRow("--style=minimal")]
    [DataRow("--style=minimal", "--style=full")]
    [DataRow("--style=full", "--style=minimal")]
    [DataRow("--style=minimal --separator==", "--style=default")]
    [DataRow("--style=full --no-scrollbar", "--style=minimal", "--scrollbar=xy")]
    public Task Style_InDefaultOptions_AppliesBeforeTheCommandLine_MatchesFzf(string defaultOptions, params string[] options) =>
        CompareAsync(new([.. options, LongPreview]) { Environment = new Dictionary<string, string?> { ["FZF_DEFAULT_OPTS"] = defaultOptions } }, "row 1 ");

    private Task<PtyResult> CompareAsync(FzfFinderCase finderCase, string text)
    {
        // --sync draws nothing before the whole list is read, so a screen without a counter is whole too.
        FzfFinderCase synced = new(["--sync", .. finderCase.Arguments]) { Candidates = ThirtyCandidates, Environment = finderCase.Environment };
        PtyScript script = new PtyScript().WaitForText("line 1 ").WaitForEndedPreview(text).Press("esc");
        return FzfFinderComparer.AssertMatchesFzfAsync(synced, script, TestContext.CancellationToken);
    }
}
