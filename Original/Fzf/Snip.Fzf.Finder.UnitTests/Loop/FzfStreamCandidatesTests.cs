using System.Text;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfStreamCandidatesTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunAsync_ReadingFailsOtherThanByIOException_CompletesUpdatesWithTheFailure()
    {
        InvalidOperationException failure = new("a defect, not a broken input");
        FzfStreamSource source = new(new StreamFailingAfterOneRead("a\n", failure), new FzfReadSettings(), new ManualClock());
        FzfStreamCandidates candidates = new(source);

        InvalidOperationException thrownByRun = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => candidates.RunAsync(TestContext.CancellationToken).WaitAsync(FinderRun.Patience, TestContext.CancellationToken));
        InvalidOperationException thrownByUpdates = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => ReadUpdatesAsync(candidates).WaitAsync(FinderRun.Patience, TestContext.CancellationToken));

        Assert.AreSame(failure, thrownByRun);
        Assert.AreSame(failure, thrownByUpdates);
    }

    private async Task ReadUpdatesAsync(FzfStreamCandidates candidates)
    {
        await foreach (FzfCandidateUpdate update in candidates.Updates.ReadAllAsync(TestContext.CancellationToken))
        {
            Assert.IsFalse(update.EndsCommand);
        }
    }

    private sealed class StreamFailingAfterOneRead(string text, Exception failure) : MemoryStream(Encoding.UTF8.GetBytes(text))
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Position == Length ? ValueTask.FromException<int>(failure) : base.ReadAsync(buffer, cancellationToken);
    }
}
