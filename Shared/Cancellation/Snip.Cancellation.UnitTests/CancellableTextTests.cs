using System.Text;

namespace Snip.Cancellation;

/// <summary>Tests of the reader and the writers of text.</summary>
[TestClass]
public sealed class CancellableTextTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Reader_GivesWhatTheCallersReaderGives(bool callerHasTheText)
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using StringReader text = new("ab\ncdef");
        using TextReader input = calls.Watch(callerHasTheText ? text : new ReaderOfTheCallersOwn(text));
        char[] buffer = new char[4];

        Assert.AreEqual('a', input.Peek());
        Assert.AreEqual('a', input.Read());
        Assert.AreEqual("b", input.ReadLine());
        Assert.AreEqual(2, input.Read(buffer, 1, 2));
        Assert.AreSequenceEqual(new[] { '\0', 'c', 'd', '\0' }, buffer);
        Assert.AreEqual(0, input.Read(buffer, 0, 0));
        Assert.AreEqual("ef", input.ReadToEnd());
        Assert.IsNull(input.ReadLine());
        Assert.AreEqual((-1, -1, 0), (input.Peek(), input.Read(), input.Read(buffer, 0, 4)));
    }

    /// <summary>Lines longer than a block, and a line ending that two blocks share.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("\n")]
    [DataRow("a\r\n\r\nb\rc\n\nd")]
    [DataRow("a\r")]
    public void Reader_ReadsTheLinesTheCallersReaderDoes(string end)
    {
        foreach (int length in new[] { 0, 1, 4094, 4095, 4096, 4097, 9000 })
        {
            string text = new string('x', length) + end;
            using CancellationTokenSource source = new();
            using CancellableCalls calls = new(source.Token);

            Assert.AreSequenceEqual(LinesOf(new StringReader(text)), LinesOf(calls.Watch(new StringReader(text))), $"{length} before {end.Length}");
        }
    }

    [TestMethod]
    public void Reader_Cancelled_GivesNoMore()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using TextReader input = calls.Watch(new StringReader("ab"));
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => input.Read());
    }

    [TestMethod]
    public async Task Reader_NothingComes_StopsWhenCancelled()
    {
        WaitingStream pipe = new();
        await CancelledRun.AssertStopsAsync(calls => calls.Watch(new ReaderOfTheCallersOwn(new StreamReader(pipe))).ReadLine(), pipe.Waits.Task);
        pipe.LetGo();
    }

    [TestMethod]
    public void Writer_WritesWhatItIsGiven()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using MemoryStream bytes = new();
        using StreamWriter given = new(bytes, Encoding.Latin1);
        using TextWriter output = calls.Watch(given);

        output.Write('é');
        output.Write("bc");
        output.Write("xdex".ToCharArray(), 1, 2);
        output.Flush();

        Assert.AreEqual("ébcde", Encoding.Latin1.GetString(bytes.ToArray()));
        Assert.AreEqual(Encoding.Latin1, output.Encoding);
    }

    [TestMethod]
    public async Task Writer_NobodyReads_StopsWhenCancelled()
    {
        WaitingStream pipe = new(canWrite: true);
        await CancelledRun.AssertStopsAsync(calls => calls.Watch(new StreamWriter(pipe)).Flush(), pipe.Waits.Task);
        pipe.LetGo();
    }

    [TestMethod]
    public void HeldText_HoldsWhatIsWritten()
    {
        using CancellableStringWriter text = new(CancellationToken.None);

        text.Write('a');
        text.Write("bc");
        text.Write("xdex".ToCharArray(), 1, 2);
        text.Write("f".AsSpan());

        Assert.AreEqual("abcdef", text.ToString());
    }

    [TestMethod]
    public void HeldText_Cancelled_TakesNoMore()
    {
        using CancellableStringWriter text = new(new CancellationToken(true));

        Assert.ThrowsExactly<OperationCanceledException>(() => text.Write('a'));
        Assert.ThrowsExactly<OperationCanceledException>(() => text.Write("a"));
        Assert.ThrowsExactly<OperationCanceledException>(() => text.Write(['a'], 0, 1));
        Assert.ThrowsExactly<OperationCanceledException>(() => text.Write("a".AsSpan()));
        Assert.AreEqual(string.Empty, text.ToString());
    }

    private static List<string> LinesOf(TextReader input)
    {
        List<string> lines = [];
        while (input.ReadLine() is string line)
        {
            lines.Add(line);
        }

        return lines;
    }

    /// <summary>A reader of a kind the library does not know.</summary>
    private sealed class ReaderOfTheCallersOwn(TextReader text) : TextReader
    {
        public override int Peek() => text.Peek();

        public override int Read() => text.Read();
    }
}
