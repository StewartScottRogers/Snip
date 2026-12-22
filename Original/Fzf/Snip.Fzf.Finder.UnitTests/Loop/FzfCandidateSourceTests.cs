using System.Text;
using System.Threading.Channels;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfCandidateSourceTests
{
    [TestMethod]
    public async Task FzfStreamCandidates_AStream_GivesItsRecordsAndTheEnd()
    {
        FzfStreamCandidates candidates = Over(new MemoryStream(Encoding.UTF8.GetBytes("a\0b\0")));

        List<FzfCandidateUpdate> updates = await ReadAsync(candidates);

        CollectionAssert.AreEqual(new[] { "a", "b" }, RecordsOf(updates));
        Assert.IsTrue(updates[^1].EndsCommand);
    }

    [TestMethod]
    public async Task FzfStreamCandidates_AReadThatFails_EndsTheInput()
    {
        FzfStreamCandidates candidates = Over(new FailingStream());

        List<FzfCandidateUpdate> updates = await ReadAsync(candidates);

        Assert.IsTrue(updates.Single().EndsCommand);
    }

    [TestMethod]
    public async Task FzfUpdateCandidates_ASource_PassesItsUpdatesAndRunsIt()
    {
        Channel<FzfCandidateUpdate> channel = Channel.CreateUnbounded<FzfCandidateUpdate>();
        using CancellationTokenSource cancellation = new();
        CancellationToken ranWith = default;
        FzfUpdateCandidates candidates = new(channel.Reader, token =>
        {
            ranWith = token;
            return Task.CompletedTask;
        });

        await candidates.RunAsync(cancellation.Token);

        Assert.AreSame(channel.Reader, candidates.Updates);
        Assert.AreEqual(cancellation.Token, ranWith);
    }

    [TestMethod]
    public void Constructors_WithoutASource_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfStreamCandidates(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfUpdateCandidates(null!, _ => Task.CompletedTask));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfUpdateCandidates(Channel.CreateUnbounded<FzfCandidateUpdate>().Reader, null!));
    }

    private static FzfStreamCandidates Over(Stream stream) =>
        new(new FzfStreamSource(stream, new FzfReadSettings { Delimiter = 0 }, new ManualClock()));

    private static async Task<List<FzfCandidateUpdate>> ReadAsync(FzfStreamCandidates candidates)
    {
        await candidates.RunAsync(CancellationToken.None).WaitAsync(FinderRun.Patience);
        List<FzfCandidateUpdate> updates = [];
        await foreach (FzfCandidateUpdate update in candidates.Updates.ReadAllAsync())
        {
            updates.Add(update);
        }

        return updates;
    }

    private static string[] RecordsOf(IEnumerable<FzfCandidateUpdate> updates) =>
        [.. updates.SelectMany(update => update.Chunks).SelectMany(chunk => chunk).Select(record => Encoding.UTF8.GetString(record))];

    private sealed class FailingStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => throw new IOException("unplugged");
    }
}
