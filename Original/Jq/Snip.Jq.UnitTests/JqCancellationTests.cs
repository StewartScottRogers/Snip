using System.IO.Pipes;
using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Jq;

/// <summary>
/// Runs that are cancelled (ADR-0439). A program says when it is at work by writing to standard error, and is cancelled a moment later.
/// None of these runs would end in hours, so no test depends on time; the limits only end one that fails.
/// </summary>
[TestClass]
public sealed class JqCancellationTests
{
    /// <summary>For one that does not stop.</summary>
    private const int Limit = 120_000;

    /// <summary>
    /// Values of 60 levels in which both members of a level are the same value: small in memory, but anything that walks through one takes 2^60 steps.
    /// </summary>
    private const string Definitions = "def d: reduce range(60) as $i (0; [., .]); def m: reduce range(60) as $i (0; {a: ., b: .}); (1 | debug) as $started | ";

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("def f: f; f")]
    [DataRow("last(repeat(1))")]
    [DataRow("last(range(1e15))")]
    [DataRow("last(limit(1e15; repeat(1)))")]
    [DataRow("0 | until(false; . + 1)")]
    [DataRow("0 | while(true; . + 1) | empty")]
    [DataRow("1 | last(recurse(.))")]
    [DataRow("reduce repeat(1) as $x (0; . + $x)")]
    [DataRow("foreach repeat(1) as $x (0; $x; empty)")]
    [DataRow("path(last(repeat(.)))")]
    public void Run_ProgramWithoutEnd_Stops(string program) => AssertStops(program);

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("try last(repeat(1)) catch 1")]
    [DataRow("(last(repeat(1)))?")]
    [DataRow("last(repeat(1)) // 1")]
    [DataRow("label $out | last(repeat(1)) | break $out")]
    [DataRow(". as [$a] ?// $a | last(repeat(1))")]
    [DataRow("try (d | tojson) catch 1")]
    [DataRow("(d == d)? // 1")]
    [DataRow("try (\"a\" * 40 + \"b\" | test(\"^(a+)+$\")) catch 1")]
    [DataRow(".a |= try last(repeat(1)) catch 1")]
    public void Run_ProgramThatCatchesEveryError_CannotCatchTheCancellation(string program) => AssertStops(program);

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("d == d")]
    [DataRow("d < d")]
    [DataRow("[d] - [d]")]
    [DataRow("m * m")]
    [DataRow("[d, d] | sort")]
    [DataRow("[d, d] | sort_by(.)")]
    [DataRow("[d, d] | group_by(.)")]
    [DataRow("[d, d] | unique")]
    [DataRow("[d, d] | unique_by(.)")]
    [DataRow("[d, d] | min")]
    [DataRow("[d, d] | max")]
    [DataRow("[d, d] | min_by(.)")]
    [DataRow("[d, d] | max_by(.)")]
    [DataRow("d as $d | [$d] | bsearch(d)")]
    [DataRow("[d] | .[[d]]")]
    [DataRow("d | contains(d)")]
    [DataRow("d | inside(d)")]
    [DataRow("d | tojson")]
    [DataRow("d | tostring")]
    [DataRow("d | @json")]
    [DataRow("d | @text")]
    [DataRow("d | @html")]
    [DataRow("d | @uri")]
    [DataRow("d | @base64")]
    [DataRow("d | @base64d")]
    [DataRow("d | @urid")]
    [DataRow("\"\\(d)\"")]
    [DataRow("d")]
    [DataRow("d | debug")]
    [DataRow("d | stderr")]
    [DataRow("d | halt_error")]
    [DataRow("d | error")]
    [DataRow("[1] | delpaths([[d], [d]])")]
    [DataRow("{a: [d]} | .a -= [d]")]
    [DataRow("jn(2e9; 1e9)")]
    [DataRow("[range(1e6)] | . - [range(1e6; 2e6)]")]
    [DataRow("[range(1e6) | 0] | .[[range(5e5) | 0] + [1]]")]
    public void Run_OneOperationWithoutEnd_Stops(string program) => AssertStops(program);

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("test(\"^(a+)+$\")")]
    [DataRow("test(\"^(a+)+$\"; \"n\")")]
    [DataRow("test(\"^(a+)+$\"; \"l\")")]
    [DataRow("[match(\"^(a+)+$\"; \"g\")]")]
    [DataRow("gsub(\"^(a+)+$\"; \"x\")")]
    [DataRow("split(\"^(a+)+$\"; null)")]
    [DataRow("[scan(\"^(a+)+$\")]")]
    public void Run_RegularExpressionWithoutEnd_Stops(string filter) => AssertStops($"\"a\" * 60 + \"b\" | {filter}");

    /// <summary>An error shows eleven bytes of the value, so it takes no walk through all of it.</summary>
    [TestMethod]
    [Timeout(Limit)]
    [DataRow("d | .a", "Cannot index array with string (\"a\")")]
    [DataRow("d | ltrimstr(1)", "startswith() requires string inputs")]
    [DataRow("d + 1", "array ([[[[[[[[[[[[[[[[[[[[[[[[[...]) and number (1) cannot be added")]
    [DataRow("d | sin", "array ([[[[[[[[[[[[[[[[[[[[[[[[[...]) number required")]
    [DataRow("d | test(\"a\")", "array ([[[[[[[[[[[[[[[[[[[[[[[[[...]) cannot be matched, as it is not a string")]
    [DataRow("try error(d) catch \"caught\" | error", "caught")]
    public void Run_ErrorAboutAHugeValue_IsShort(string program, string expected)
    {
        (int exitCode, string output, string error) = JqRunner.Run(["-n", Definitions + program]);

        Assert.AreEqual((5, string.Empty), (exitCode, output));
        StringAssert.Contains(error, expected);
    }

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("1 ", "empty")]
    [DataRow("1 ", ".")]
    [DataRow("1 ", "-s", ".")]
    [DataRow("1 ", "-n", "last(inputs)")]
    [DataRow("a\n", "-R", "empty")]
    [DataRow("a", "-R", "empty")]
    [DataRow(" ", ".")]
    [DataRow("[", "--stream", "empty")]
    [DataRow("\"a\" ", "--seq", "empty")]
    public void Run_InputWithoutEnd_Stops(string text, params string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        using EndlessText input = new(text, cancelling);
        using DroppingWriter output = new();

        AssertCancelled(arguments, input, output, TextWriter.Null, cancelling);
    }

    [TestMethod]
    [Timeout(Limit)]
    public void Run_OutputWithoutEnd_Stops()
    {
        using CancellationTokenSource cancelling = new();
        using CancellingWriter output = new(cancelling, TimeSpan.Zero);

        AssertCancelled(["-n", "repeat(1)"], TextReader.Null, output, TextWriter.Null, cancelling);

        Assert.AreEqual(1, output.Writes);
    }

    [TestMethod]
    [Timeout(Limit)]
    public async Task Run_StandardInputGivesNothing_Stops()
    {
        using AnonymousPipeServerStream server = new(PipeDirection.Out);
        using AnonymousPipeClientStream client = new(PipeDirection.In, server.ClientSafePipeHandle);
        using CancellationTokenSource cancelling = new();
        using StreamReader reader = new(client);
        cancelling.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Task.Run(() => Run(["."], reader, TextWriter.Null, TextWriter.Null, cancelling.Token), CancellationToken.None).WaitAsync(TestContext.CancellationToken));

        // The read that was left behind ends now. On Linux the client cannot be closed before.
        await server.DisposeAsync();
    }

    [TestMethod]
    [Timeout(Limit)]
    public async Task Run_NobodyReadsTheOutput_Stops()
    {
        using AnonymousPipeServerStream server = new(PipeDirection.In);
        using AnonymousPipeClientStream client = new(PipeDirection.Out, server.ClientSafePipeHandle);
        using CancellationTokenSource cancelling = new();
        StreamWriter writer = new(client) { AutoFlush = true };
        cancelling.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Task.Run(() => Run(["-n", "repeat(1)"], TextReader.Null, writer, TextWriter.Null, cancelling.Token), CancellationToken.None).WaitAsync(TestContext.CancellationToken));

        // Ends the write that was left behind.
        await server.DisposeAsync();
    }

    [TestMethod]
    public void Run_CancelledBefore_DoesNothing()
    {
        using CancellationTokenSource cancelling = new();
        cancelling.Cancel();
        using StringWriter output = new();

        AssertCancelled(["-n", "1"], TextReader.Null, output, TextWriter.Null, cancelling);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    /// <summary>The program fails, or succeeds, but what stopped it is the cancellation.</summary>
    [TestMethod]
    public void Run_FailsOnceItIsCancelled_IsCancelled()
    {
        using CancellationTokenSource cancelling = new();
        using FailingWriter output = new(cancelling);

        OperationCanceledException exception = Assert.ThrowsExactly<OperationCanceledException>(
            () => Run(["-n", "1"], TextReader.Null, output, TextWriter.Null, cancelling.Token));

        Assert.AreEqual(cancelling.Token, exception.CancellationToken);
        Assert.IsInstanceOfType<NotSupportedException>(exception.InnerException);
    }

    [TestMethod]
    public void Run_FailsWithoutBeingCancelled_FailsInItsOwnWay()
    {
        using CancellationTokenSource cancelling = new();
        using FailingWriter output = new(null);

        Assert.ThrowsExactly<NotSupportedException>(() => Run(["-n", "1"], TextReader.Null, output, TextWriter.Null, cancelling.Token));
    }

    [TestMethod]
    public void Run_CanBeCancelledButIsNot_GivesItsResult()
    {
        const string Program = "(\"b\" * 3 | [match(\"b\"; \"g\").offset]), (\"a,b\" / \",\"), ([3, 1, 2] | sort), (\"xaxa\" | indices(\"a\")), (\"ab\" | contains(\"b\")), ([1, 2] - [2]), ({a: 1} | .a)";
        using CancellationTokenSource cancelling = new();
        using StringWriter output = new();

        Assert.AreEqual(0, Run(["-nc", Program], TextReader.Null, output, TextWriter.Null, cancelling.Token));

        Assert.AreEqual("[0,1,2]\n[\"a\",\"b\"]\n[1,2,3]\n[1,3]\ntrue\n[1]\n1\n", output.ToString());
    }

    private static int Run(string[] arguments, TextReader input, TextWriter output, TextWriter error, CancellationToken cancellation) =>
        new JqCommand(JqRunner.System(new FakeJqFiles(), windows: false, [])).Run(new SnipInvocation(arguments, input, output, error, cancellation));

    private static void AssertCancelled(string[] arguments, TextReader input, TextWriter output, TextWriter error, CancellationTokenSource cancelling) =>
        Assert.ThrowsExactly<OperationCanceledException>(() => Run(arguments, input, output, error, cancelling.Token));

    private static void AssertStops(string program)
    {
        using CancellationTokenSource cancelling = new();
        using CancellingWriter error = new(cancelling, TimeSpan.FromMilliseconds(50));

        AssertCancelled(["-n", Definitions + program], TextReader.Null, TextWriter.Null, error, cancelling);

        Assert.IsGreaterThan(0, error.Writes);
    }

    /// <summary>The same text again and again, which cancels the run once it has given some of it.</summary>
    private sealed class EndlessText(string text, CancellationTokenSource cancelling) : TextReader
    {
        private long position;

        public override int Peek() => text[(int)(position % text.Length)];

        public override int Read()
        {
            if (position == 20_000)
            {
                cancelling.Cancel();
            }

            int next = Peek();
            position++;
            return next;
        }
    }

    /// <summary>
    /// Keeps nothing of what is written. A <see cref="StringWriter"/> is written to where the run is, but of any other writer each write is
    /// handed to a thread of its own (ADR-0439), which for the thousands of results of an endless input takes minutes on a busy computer.
    /// </summary>
    private sealed class DroppingWriter : StringWriter
    {
        public override void Write(string? value)
        {
        }
    }

    /// <summary>Cancels the run a while after the first write.</summary>
    private sealed class CancellingWriter(CancellationTokenSource cancelling, TimeSpan delay) : StringWriter
    {
        public int Writes { get; private set; }

        public override void Write(string? value)
        {
            Writes++;
            if (delay == TimeSpan.Zero)
            {
                cancelling.Cancel();
            }
            else if (Writes == 1)
            {
                // Not CancelAfter: its timer needs a thread of the pool, which the tests beside this one may all be using.
                new Thread(() =>
                {
                    Thread.Sleep(delay);
                    cancelling.Cancel();
                })
                { IsBackground = true }.Start();
            }
        }
    }

    /// <summary>Fails at the first write, after cancelling the run when it is given one.</summary>
    private sealed class FailingWriter(CancellationTokenSource? cancelling) : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(string? value)
        {
            cancelling?.Cancel();
            throw new NotSupportedException("stopped");
        }
    }
}
