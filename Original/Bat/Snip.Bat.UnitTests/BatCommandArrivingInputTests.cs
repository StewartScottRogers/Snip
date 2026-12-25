using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>Standard input that comes in pieces, measured on 2026-12-24 with the pinned bat 0.27.0 (Windows x64) and a pause after each piece.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    [DataRow("-pp", "one\n|two\n", "|one\n|one\ntwo\n")]
    [DataRow("--paging=never", "one\n|two\n", "|one\n|one\ntwo\n")]
    [DataRow("-n", "one\n|two\n", "|   1 one\n|   1 one\n   2 two\n")]
    [DataRow("-pp", "thr|ee\n|x", "||three\n|three\n|three\nx")]
    [DataRow("-pp -u", "thr|ee\n|x", "||three\n|three\nx")]
    [DataRow("-pp", "a\r|\nb\u00C3|\u00A9\n", "||a\r\n|a\r\nb\u00C3\u00A9\n")]
    [DataRow("-n", "\u00EF|\u00BB\u00BFx\n|y\n", "||   1 x\n|   1 x\n   2 y\n")]
    [DataRow("-pp -r=-1:", "one\n|two\n", "||")]
    public void Run_InputInPieces_PrintsEachLineBeforeItAsksForMore(string arguments, string pieces, string printedAtEachRead)
    {
        (string output, ArrivingInput input) = RunArriving(arguments, pieces.Split('|'));

        Assert.AreEqual(printedAtEachRead, string.Join('|', input.PrintedAtEachRead), output);
    }

    [TestMethod]
    [DataRow("-pp -r 1:1", 2, "one\n")]
    [DataRow("-pp -r 2:2", 3, "two\n")]
    [DataRow("-n -r 1:1", 2, "   1 one\n")]
    [DataRow("-pp -r 1:1 - -", 4, "one\nthree\n")]
    public void Run_LineRange_StopsReadingAtTheFirstLinePastIt(string arguments, int reads, string expected)
    {
        (string output, ArrivingInput input) = RunArriving(arguments, "one\n", "two\n", "three\n", "four\n", "five\n");

        Assert.AreEqual(expected, output);
        Assert.HasCount(reads, input.PrintedAtEachRead);
    }

    [TestMethod]
    [DataRow("-pp")]
    [DataRow("-n")]
    public async Task Run_CancelledWhileItWaitsForInput_EndsAndLeavesNoReadBehind(string argument)
    {
        using MemoryStream bytes = new();
        using StreamWriter output = new(bytes);
        using ArrivingInput pieces = new(() => string.Empty, true, "one\n");
        using StreamReader input = new(pieces);
        using CancellationTokenSource stop = new();
        Task<int> run = Task.Factory.StartNew(
            () => new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation([argument], input, output, TextWriter.Null, stop.Token)),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        await pieces.Waits;
        string printed = Encoding.UTF8.GetString(bytes.ToArray());
        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => run);
        Assert.EndsWith("one\n", printed);
        Assert.IsTrue(SpinWait.SpinUntil(() => pieces.WaitWasEnded, TimeSpan.FromSeconds(30)));
    }

    [TestMethod]
    public void Run_CancelledWhilePrinting_EndsWithoutAnExitCode()
    {
        using CancellationTokenSource stop = new();
        using CancellingWriter output = new(stop, null);
        using StringReader input = new("one\ntwo\n");

        Assert.ThrowsExactly<OperationCanceledException>(() => new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation(["-pp"], input, output, TextWriter.Null, stop.Token)));
        Assert.AreEqual("one\n", output.ToString());
    }

    [TestMethod]
    public void Run_FailureOfACancelledRun_IsReportedAsTheCancellation()
    {
        using CancellationTokenSource stop = new();
        using CancellingWriter output = new(stop, new IOException("gone"));
        using StringReader input = new("one\n");

        OperationCanceledException cancelled = Assert.ThrowsExactly<OperationCanceledException>(
            () => new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation(["-pp"], input, output, TextWriter.Null, stop.Token)));

        Assert.IsInstanceOfType<IOException>(cancelled.InnerException);
    }

    [TestMethod]
    public void Run_InputThatCannotBeRead_IsReportedAndTheNextInputPrinted()
    {
        BatRunResult unreadable = RunFailing(new UnauthorizedAccessException());
        BatRunResult undecodable = RunFailing(new InvalidDataException("Bad data."));

        Assert.AreEqual(new BatRunResult(1, "a\nb\n", BatRunResult.ErrorPrefix + "Permission denied (os error 13)\n"), unreadable);
        Assert.AreEqual(new BatRunResult(1, "a\nb\n", BatRunResult.ErrorPrefix + "Bad data.\n"), undecodable);
    }

    [TestMethod]
    public void Run_OutputNobodyReads_EndsTheRunBeforeMoreInputIsAskedFor()
    {
        using ArrivingInput pieces = new(() => string.Empty, false, "one\n", "two\n");
        using StreamReader input = new(pieces);
        using CancellingWriter output = new(null, new IOException("gone"));

        Assert.ThrowsExactly<IOException>(() => new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation(["-pp"], input, output, TextWriter.Null, CancellationToken.None)));
        Assert.HasCount(1, pieces.PrintedAtEachRead);
    }

    [TestMethod]
    public void Run_TextWithACharacterSplitBetweenReads_KeepsIt()
    {
        string text = new string('x', 2728) + "\U0001F600é\n";

        Assert.AreEqual(new BatRunResult(0, text, string.Empty), new BatTestSystem { StandardInput = text }.Run());
        Assert.AreEqual(new BatRunResult(0, "a\uFFFD", string.Empty), new BatTestSystem { StandardInput = "a\uD83D" }.Run());
    }

    private static (string Output, ArrivingInput Input) RunArriving(string arguments, params string[] pieces)
    {
        MemoryStream bytes = new();
        StreamWriter output = new(bytes, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        ArrivingInput input = new(() => Encoding.Latin1.GetString(bytes.ToArray()), false, pieces);
        _ = new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation(arguments.Split(' '), new StreamReader(input), output, TextWriter.Null, CancellationToken.None));
        output.Flush();
        return (Encoding.Latin1.GetString(bytes.ToArray()), input);
    }

    private static BatRunResult RunFailing(Exception failure)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        using StreamReader input = new(new ArrivingInput(() => throw failure, false));
        int exitCode = new BatCommand(new BatTestSystem().ToSystem()).Run(new SnipInvocation(["-", "a.txt"], input, output, error, CancellationToken.None));
        return new BatRunResult(exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Cancels the run, or fails, at a write.</summary>
    private sealed class CancellingWriter(CancellationTokenSource? stop, Exception? failure) : StringWriter
    {
        public override void Write(string? value)
        {
            stop?.Cancel();
            if (failure is not null)
            {
                throw failure;
            }

            base.Write(value);
        }
    }
}
