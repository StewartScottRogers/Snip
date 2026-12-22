using System.Text;

namespace Snip.Fzf.Source.Reading;

[TestClass]
public sealed class FzfStreamSourceTests
{
    private static readonly FzfReadSettings Lines = new();
    private static readonly TimeSpan Interval = FzfReadSettings.DefaultPublishInterval;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        ManualTimeProvider clock = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfStreamSource(null!, Lines, clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfStreamSource(ScriptedStream.Ended(), null!, clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfStreamSource(ScriptedStream.Ended(), Lines, null!));
    }

    [TestMethod]
    public async Task ReadToEndAsync_LinesEndingInNewline_PublishesEveryLineAndSignalsEnd()
    {
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\nb\n")), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b" }, await ChunksAsync(source));
        Assert.IsTrue(source.EndOfInput.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReadToEndAsync_EmptyStream_PublishesNothing()
    {
        FzfStreamSource source = new(ScriptedStream.Ended(), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        Assert.IsEmpty(await ChunksAsync(source));
        Assert.IsTrue(source.EndOfInput.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReadToEndAsync_LastLineWithoutNewline_KeepsIt()
    {
        // Measured: printf 'a\nb' | fzf -f '' prints a and b.
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\nb")), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_EmptyLines_KeepsThemAsRecords()
    {
        // Measured: printf 'a\n\nb\n' | fzf -f '' prints a, an empty line and b.
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\n\nb\n")), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a||b" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_LineSplitAcrossReads_JoinsIt()
    {
        ScriptedStream stream = ScriptedStream.Ended(Bytes("ab"), Bytes("c\nd"), Bytes("e\n"));
        FzfStreamSource source = new(stream, Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "abc|de" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_Read0_EndsRecordsAtNulAndKeepsNewlinesAndCarriageReturns()
    {
        // Measured on Windows and Linux: printf 'a\r\n\0b\0' | fzf -f '' --read0 --print0 prints a\r\n NUL b NUL.
        FzfReadSettings read0 = new() { Delimiter = 0 };
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\r\n\0b\0c")), read0, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a\r\n|b|c" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_CrLfWhereFzfTrimsIt_DropsTheCarriageReturn()
    {
        // Measured on Windows: printf 'a\r\nb\r\n' | fzf -f '' prints a\n b\n; a lone CR (a\rb) is kept.
        FzfReadSettings windows = new() { TrimsCarriageReturn = true };
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\r\nb\r\nc\rd\n")), windows, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b|c\rd" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_CrLfWhereFzfKeepsIt_KeepsTheCarriageReturn()
    {
        // Measured on Linux: printf 'a\r\nb\r\n' | fzf -f '' prints a\r\n b\r\n.
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\r\nb\r\n")), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a\r|b\r" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_CrLfSplitAcrossReads_DropsTheCarriageReturn()
    {
        FzfReadSettings windows = new() { TrimsCarriageReturn = true };
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\r"), Bytes("\nb\r\n")), windows, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_InvalidUtf8_KeepsTheBytes()
    {
        FzfStreamSource source = new(ScriptedStream.Ended([(byte)'a', 0xFF, 0xFE, (byte)'b', (byte)'\n']), Lines, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        IReadOnlyList<byte[]> chunk = await source.Chunks.ReadAsync(TestContext.CancellationToken);
        CollectionAssert.AreEqual(new byte[] { (byte)'a', 0xFF, 0xFE, (byte)'b' }, chunk[0]);
    }

    [TestMethod]
    public async Task ReadToEndAsync_LineLongerThanOneRead_KeepsItWhole()
    {
        // Measured: a 300,000-byte line then "short" through fzf -f '' prints 300,007 bytes; -f short prints short.
        string longLine = new('x', 300_000);
        FzfReadSettings windows = new() { TrimsCarriageReturn = true };
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes(longLine + "\r\nshort\r\n")), windows, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { longLine + "|short" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_MoreRecordsThanAChunkHolds_PublishesFullChunksThenTheRest()
    {
        FzfReadSettings pairs = new() { ChunkSize = 2 };
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\nb\nc\nd\ne\n")), pairs, new ManualTimeProvider());

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b", "c|d", "e" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_ChunkFillsWhileStreamIsOpen_PublishesItAtOnce()
    {
        ScriptedStream stream = new();
        ManualTimeProvider clock = new();
        FzfStreamSource source = new(stream, new FzfReadSettings { ChunkSize = 2 }, clock);
        Task reading = source.ReadToEndAsync(TestContext.CancellationToken);

        stream.Deliver(Bytes("a\nb\nc\n"));

        Assert.AreEqual("a|b", Text(await source.Chunks.ReadAsync(TestContext.CancellationToken)));
        await clock.WhenTimersArmedAsync(1);
        Assert.IsFalse(source.Chunks.TryRead(out _));
        Assert.IsFalse(source.EndOfInput.IsCompleted);
        stream.End();
        await reading;
        Assert.AreEqual("c", Text(await source.Chunks.ReadAsync(TestContext.CancellationToken)));
    }

    [TestMethod]
    public async Task ReadToEndAsync_StreamSilentForTheInterval_PublishesWhatItHas()
    {
        ScriptedStream stream = new();
        ManualTimeProvider clock = new();
        FzfStreamSource source = new(stream, Lines, clock);
        Task reading = source.ReadToEndAsync(TestContext.CancellationToken);

        stream.Deliver(Bytes("a\n"));
        await clock.WhenTimersArmedAsync(1);
        Assert.IsFalse(source.Chunks.TryRead(out _));
        clock.Advance(Interval);

        Assert.AreEqual("a", Text(await source.Chunks.ReadAsync(TestContext.CancellationToken)));
        Assert.IsFalse(source.EndOfInput.IsCompleted);
        stream.Deliver(Bytes("b\n"));
        stream.End();
        await reading;
        CollectionAssert.AreEqual(new[] { "b" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_MoreBytesBeforeTheInterval_WaitsOnlyTheTimeLeftForTheOldestRecord()
    {
        ScriptedStream stream = new();
        ManualTimeProvider clock = new();
        FzfStreamSource source = new(stream, Lines, clock);
        Task reading = source.ReadToEndAsync(TestContext.CancellationToken);
        stream.Deliver(Bytes("a\n"));
        await clock.WhenTimersArmedAsync(1);
        clock.Advance(TimeSpan.FromMilliseconds(4));

        stream.Deliver(Bytes("b\n"));
        await clock.WhenTimersArmedAsync(2);
        clock.Advance(TimeSpan.FromMilliseconds(5));
        Assert.IsFalse(source.Chunks.TryRead(out _));
        clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.AreEqual("a|b", Text(await source.Chunks.ReadAsync(TestContext.CancellationToken)));
        stream.End();
        await reading;
    }

    [TestMethod]
    public async Task ReadToEndAsync_BytesKeepArrivingPastTheInterval_PublishesWithoutWaitingForSilence()
    {
        ManualTimeProvider clock = new();
        ScriptedStream stream = new();
        stream.Deliver(Bytes("a\n"));
        stream.Deliver(() => clock.Advance(Interval), Bytes("b\n"));
        stream.Deliver(Bytes("c\n"));
        stream.End();
        FzfStreamSource source = new(stream, Lines, clock);

        await source.ReadToEndAsync(TestContext.CancellationToken);

        CollectionAssert.AreEqual(new[] { "a|b", "c" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_IntervalPassesAsAnUnfinishedReadStarts_PublishesEveryRecord()
    {
        ManualTimeProvider clock = new();
        ScriptedStream stream = new();
        stream.Deliver(Bytes("a\n"));
        StreamReportingUnfinishedReads slowToStart = new(stream, whenUnfinished: () => clock.Advance(Interval + Interval));
        FzfStreamSource source = new(slowToStart, Lines, clock);

        Task reading = source.ReadToEndAsync(TestContext.CancellationToken);

        Assert.AreEqual("a", Text(await source.Chunks.ReadAsync(TestContext.CancellationToken)));
        Assert.IsFalse(source.EndOfInput.IsCompleted);
        stream.Deliver(Bytes("b\n"));
        stream.End();
        await reading;
        CollectionAssert.AreEqual(new[] { "b" }, await ChunksAsync(source));
    }

    [TestMethod]
    public async Task ReadToEndAsync_Sync_HoldsEveryChunkUntilTheStreamEnds()
    {
        ScriptedStream stream = new();
        ManualTimeProvider clock = new();
        FzfStreamSource source = new(stream, new FzfReadSettings { ChunkSize = 2, HoldsUntilEnd = true }, clock);
        Task reading = source.ReadToEndAsync(TestContext.CancellationToken);

        stream.Deliver(Bytes("a\nb\nc\n"));
        await stream.WhenReadsHaveWaitedAsync(2);
        clock.Advance(TimeSpan.FromSeconds(1));
        stream.Deliver(Bytes("d\ne\n"));
        await stream.WhenReadsHaveWaitedAsync(3);
        clock.Advance(TimeSpan.FromSeconds(1));
        stream.Deliver(Bytes("f"));
        await stream.WhenReadsHaveWaitedAsync(4);
        Assert.IsFalse(source.Chunks.TryRead(out _));
        Assert.IsFalse(source.EndOfInput.IsCompleted);
        stream.End();
        await reading;

        CollectionAssert.AreEqual(new[] { "a|b", "c|d", "e", "f" }, await ChunksAsync(source));
        Assert.IsTrue(source.EndOfInput.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReadToEndAsync_Cancelled_StopsAndCancelsEndOfInputAndChunks()
    {
        ScriptedStream stream = new();
        ManualTimeProvider clock = new();
        FzfStreamSource source = new(stream, Lines, clock);
        using CancellationTokenSource cancellation = new();
        Task reading = source.ReadToEndAsync(cancellation.Token);
        stream.Deliver(Bytes("a\n"));
        await clock.WhenTimersArmedAsync(1);

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => reading);
        Assert.IsTrue(source.EndOfInput.IsCanceled);
        await Assert.ThrowsAsync<OperationCanceledException>(() => source.Chunks.Completion);
        Assert.IsFalse(source.Chunks.TryRead(out _));
    }

    [TestMethod]
    public async Task ReadToEndAsync_StreamFails_FaultsEndOfInputAndChunksWithTheFailure()
    {
        ScriptedStream stream = new();
        stream.Deliver(Bytes("a\n"));
        stream.Deliver(() => throw new IOException("broken pipe"), []);
        FzfStreamSource source = new(stream, Lines, new ManualTimeProvider());

        IOException failure = await Assert.ThrowsExactlyAsync<IOException>(() => source.ReadToEndAsync(TestContext.CancellationToken));

        Assert.AreEqual("broken pipe", failure.Message);
        Assert.AreSame(failure, source.EndOfInput.Exception?.InnerException);
        Assert.AreSame(failure, source.Chunks.Completion.Exception?.InnerException);
    }

    [TestMethod]
    public async Task ReadToEndAsync_CalledTwice_Throws()
    {
        FzfStreamSource source = new(ScriptedStream.Ended(Bytes("a\n")), Lines, new ManualTimeProvider());
        await source.ReadToEndAsync(TestContext.CancellationToken);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => source.ReadToEndAsync(TestContext.CancellationToken));
    }

    private static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(text);

    private static string Text(IReadOnlyList<byte[]> chunk) => string.Join('|', chunk.Select(record => Encoding.Latin1.GetString(record)));

    private async Task<List<string>> ChunksAsync(FzfStreamSource source)
    {
        List<string> chunks = [];
        await foreach (IReadOnlyList<byte[]> chunk in source.Chunks.ReadAllAsync(TestContext.CancellationToken))
        {
            chunks.Add(Text(chunk));
        }

        return chunks;
    }

    /// <summary>Reads <paramref name="inner"/>, running <paramref name="whenUnfinished"/> before it returns a read that has not finished.</summary>
    private sealed class StreamReportingUnfinishedReads(Stream inner, Action whenUnfinished) : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ValueTask<int> read = inner.ReadAsync(buffer, cancellationToken);
            if (!read.IsCompleted)
            {
                whenUnfinished();
            }

            return read;
        }
    }
}
