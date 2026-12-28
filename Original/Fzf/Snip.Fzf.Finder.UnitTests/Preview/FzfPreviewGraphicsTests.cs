using System.Text;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Preview;

/// <summary>Graphics in a preview command's output reaching the terminal of a whole finder.</summary>
[TestClass]
public sealed class FzfPreviewGraphicsTests
{
    private const string Sixel = "\u001bPq#0;2;0;0;0#0~~~-~~~\u001b\\";

    /// <summary>
    /// What the pinned fzf 0.76.0 (linux_amd64) wrote on a pseudo-terminal of 10 rows by 60 columns for
    /// <c>--preview='cat sixel_first'</c>, the file holding <see cref="Sixel"/> and then <c>after</c> (measured in a Linux
    /// container, 2026-12-27): the cursor at column 33 of the preview's first row, the image between <c>ESC 7</c> and <c>ESC 8</c>.
    /// </summary>
    private const string MeasuredImage = "\u001b[33G\u001b7" + Sixel + "\u001b8";

    [TestMethod]
    public async Task Preview_OfASixelImage_WritesItOnceAtThePreviewsFirstCell()
    {
        PreviewRun run = new(new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, Sixel + "\nafter\n")), "--preview=cat sixel_first");
        await run.SeesAsync("4/4", "1/2");

        string written = Written(run);
        int image = written.IndexOf(MeasuredImage, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, image);
        Assert.AreEqual(image, written.LastIndexOf(MeasuredImage, StringComparison.Ordinal));
        AnsiScreen before = new(new TerminalSize(60, 10));
        before.Write(Encoding.UTF8.GetBytes(written[..(image + "\u001b[33G".Length)]));
        Assert.AreEqual((1, 32), (before.CursorRow, before.CursorColumn));
        Assert.IsFalse(run.Screen.Frame.ToString().Contains("after", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Preview_OfASixelImageBelowTextWhereTheTerminalHasAPixelHeight_WritesIt()
    {
        PreviewRun run = new(new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "head\n" + Sixel + "\nafter\n")), "--preview=cat sixel_below");
        run.Terminal.Script.RaiseResize(new TerminalSize(60, 10) { PixelHeight = 320 });
        await run.SeesAsync("4/4", "after");

        Assert.Contains(Sixel, Written(run), StringComparison.Ordinal);
    }

    private static string Written(PreviewRun run) =>
        string.Concat(run.Terminal.Script.Writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));
}
