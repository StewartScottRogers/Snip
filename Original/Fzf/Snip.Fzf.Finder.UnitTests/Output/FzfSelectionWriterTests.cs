using System.Text;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Filter;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Finder.Output;

[TestClass]
public sealed class FzfSelectionWriterTests
{
    [TestMethod]
    public async Task WriteAsync_Accepted_WritesQueryKeyQueuedLinesThenItems()
    {
        string written = await WriteAsync(FzfExitKind.Accepted, ["a", "b"], "--print-query", "--expect=f1");

        Assert.AreEqual("q\nf1\nqueued\na\nb\n", written);
    }

    [TestMethod]
    public async Task WriteAsync_Print0_EndsEveryLineWithNul()
    {
        string written = await WriteAsync(FzfExitKind.Accepted, ["a", "b"], "--print-query", "--print0");

        Assert.AreEqual("q\0queued\0a\0b\0", written);
    }

    [TestMethod]
    public async Task WriteAsync_NoMatch_WritesTheQueryKeyAndQueuedLines()
    {
        string written = await WriteAsync(FzfExitKind.NoMatch, [], "--print-query", "--expect=f1");

        Assert.AreEqual("q\nf1\nqueued\n", written);
    }

    [TestMethod]
    public async Task WriteAsync_Aborted_WritesNothing()
    {
        string written = await WriteAsync(FzfExitKind.Aborted, [], "--print-query", "--expect=f1");

        Assert.AreEqual(string.Empty, written);
    }

    [TestMethod]
    public async Task WriteAsync_AcceptNth_WritesOnlyThoseFields()
    {
        string written = await WriteAsync(FzfExitKind.Accepted, ["a:b:c"], "--delimiter=:", "--accept-nth=2");

        Assert.AreEqual("queued\nb\n", written);
    }

    [TestMethod]
    public async Task WriteAsync_AcceptNthTemplate_WritesTheFilledTemplate()
    {
        // The bytes fzf --filter prints for the same lines: each record's position, then its second field.
        string written = await WriteAsync(FzfExitKind.Accepted, ["a:b:c", "d::f"], "--delimiter=:", "--with-nth={n} {1}", "--accept-nth={n}:{2}-{3}");

        Assert.AreEqual("queued\n0:b-c\n1:-f\n", written);
    }

    private static async Task<string> WriteAsync(FzfExitKind kind, string[] lines, params string[] arguments)
    {
        FzfOptions options = FinderRun.OptionsOf(arguments);
        FzfItemStore store = new(FzfFilterSettings.From(options));
        store.AppendChunk(ScriptedCandidates.RecordsOf(lines));
        FzfExitRequest request = new(kind, "q", store.Snapshot().Candidates, "f1");
        using MemoryStream output = new();

        await new FzfSelectionWriter(output, options).WriteAsync(request, ["queued"], CancellationToken.None);

        return Encoding.UTF8.GetString(output.ToArray());
    }
}
