using System.Text;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Diff;

// -l, --paginate: each comparison's output through pr (ADR-0597).
[TestClass]
public sealed class DiffPaginateTests
{
    private const string Changed = "1c1\n< a\n---\n> b\n";

    private static DiffRun Two() => new DiffRun().With("x", "a\n").With("y", "b\n").With("z", "a\n").With("e", string.Empty).With("f", string.Empty);

    [TestMethod]
    [DataRow("-l")]
    [DataRow("--paginate")]
    public void FilesThatDiffer_GoThroughPr_HeadedByTheCommandLine(string option)
    {
        DiffRun run = Two();

        Assert.AreEqual((1, $"<diff {option} x y>\n{Changed}<end>\n", string.Empty), run.Run(option, "x", "y"));
        CollectionAssert.AreEqual(new[] { $"/usr/bin/pr -h diff {option} x y" }, run.Pager.Started);
        Assert.AreEqual(1, run.Pager.Stopped);
    }

    [TestMethod]
    public void ATitle_IsOneArgument_WithNamesAndLabelsQuotedAsDiffQuotesThem()
    {
        DiffRun run = new DiffRun().With("-h; rm $x", "a\n").With("y", "b\n");

        _ = run.Run("-l", "--label", "it's \"q\"", "--", "-h; rm $x", "y");

        CollectionAssert.AreEqual(
            new[] { "/usr/bin/pr -h diff -l --label 'it'\\''s \"q\"' -- \"it's \\\"q\\\"\" y" },
            run.Pager.Started);
    }

    [TestMethod]
    [DataRow(0, "x", "z")]
    [DataRow(0, "-n", "x", "z")]
    [DataRow(0, "-y", "--suppress-common-lines", "x", "z")]
    [DataRow(0, "--line-format=", "x", "z")]
    [DataRow(0, "-D", "N", "e", "f")]
    [DataRow(1, "-q", "x", "y")]
    public void WithNothingToPaginate_PrIsNotStarted(int exitCode, params string[] arguments)
    {
        DiffRun run = Two();

        Assert.AreEqual(exitCode, run.Run(["-l", .. arguments]).ExitCode);
        Assert.IsEmpty(run.Pager.Started);
    }

    [TestMethod]
    [DataRow(0, "-y", "e", "f")]
    [DataRow(0, "-y", "x", "x")]
    [DataRow(1, "--line-format=", "x", "y")]
    [DataRow(0, "--old-group-format=", "x", "z")]
    public void SideBySide_AndFilesThatDiffer_StartPr_AsDiffDoes(int exitCode, params string[] arguments)
    {
        DiffRun run = Two();

        Assert.AreEqual(exitCode, run.Run(["-l", .. arguments]).ExitCode);
        Assert.HasCount(1, run.Pager.Started);
    }

    [TestMethod]
    public void WhatDiffSaysItself_DoesNotGoThroughPr()
    {
        DiffRun run = new DiffRun().Folder("a", "b")
            .With("a/f", "a\n").With("b/f", "b\n").With("a/only", "o\n").With("a/same", "s\n").With("b/same", "s\n");

        (int exitCode, string output, _) = run.Run("-l", "-r", "-s", "a", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual($"<diff -l -r -s a/f b/f>\n{Changed}<end>\nOnly in a: only\nFiles a/same and b/same are identical\n", output);
    }

    [TestMethod]
    [DataRow(1, "failed (exit status 1)")]
    [DataRow(126, "could not be invoked")]
    [DataRow(127, "not found")]
    public void APrThatFails_EndsTheWholeRun(int status, string how)
    {
        DiffRun run = Two();
        run.Pager.ExitStatus = status;

        (int exitCode, string output, string error) = run.Run("-l", "--from-file=x", "y", "y");

        Assert.AreEqual((2, $"diff: subsidiary program '/usr/bin/pr' {how}\n"), (exitCode, error));
        Assert.AreEqual($"<diff -l --from-file=x x y>\n{Changed}<end>\n", output.Replace("'", string.Empty, StringComparison.Ordinal));
        Assert.HasCount(1, run.Pager.Started);
    }

    [TestMethod]
    [DataRow(2, "not found")]
    [DataRow(13, "could not be invoked")]
    public void APrThatCannotBeStarted_IsSaidAsDiffSaysIt(int systemError, string how)
    {
        DiffRun run = Two();
        run.Pager.StartError = systemError;

        Assert.AreEqual((2, string.Empty, $"diff: subsidiary program '/usr/bin/pr' {how}\n"), run.Run("-l", "x", "y"));
    }

    [TestMethod]
    public void OnWindows_NoProgramIsStarted_AndDiffsAnswerIsGiven()
    {
        DiffRun run = new DiffRun { Windows = true }.With("x", "a\n").With("y", "b\n");

        Assert.AreEqual((2, string.Empty, "diff: subsidiary program '/usr/bin/pr' not found\n"), run.Run("-l", "x", "y"));
        Assert.IsEmpty(run.Pager.Started);
    }

    [TestMethod]
    public void ACallThatMayStartNoProgram_StartsNone()
    {
        DiffRun run = Two();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        // Whoever refused reports it, once (SideEffectRefusingCommand), so diff writes no line of its own.
        Assert.AreEqual((2, string.Empty, string.Empty), run.Run("-l", "x", "y"));
        Assert.IsEmpty(run.Pager.Started);
        Assert.AreEqual("running '/usr/bin/pr' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    public void WhatPrComplainsOf_GoesToStandardError()
    {
        DiffRun run = Two();
        run.Pager.Complaint = "pr: oh\n";

        Assert.AreEqual("pr: oh\n", run.Run("-l", "x", "y").Error);
    }

    [TestMethod]
    public void AutoColour_IsNotColouredThroughPr()
    {
        DiffRun run = Two();
        run.Terminal = true;

        Assert.DoesNotContain("\u001b", run.Run("-l", "--color", "x", "y").Output);
        Assert.Contains("\u001b", run.Run("-l", "--color=always", "x", "y").Output);
    }

    [TestMethod]
    public void AByteWriter_GetsPrsBytesAsTheyAre()
    {
        DiffRun run = new DiffRun().With("y", "b\n");
        run.Files["x"] = [0xff, (byte)'\n'];
        using MemoryStream bytes = new();
        using StreamWriter output = new(bytes, new UTF8Encoding(false));

        int exitCode = run.Command().Run(new SnipInvocation(["-l", "x", "y"], TextReader.Null, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(1, exitCode);
        Assert.Contains((byte)0xff, bytes.ToArray());
    }

    [TestMethod]
    public void ARunCancelledWhilePrIsFed_StopsItAndEnds()
    {
        DiffRun run = Two();
        using CancellationTokenSource cancelled = new();
        run.Pager.OnWrite = () =>
        {
            cancelled.Cancel();
            cancelled.Token.ThrowIfCancellationRequested();
        };

        _ = Assert.ThrowsExactly<OperationCanceledException>(() => run.RunOn(TextReader.Null, cancelled.Token, "-l", "x", "y"));
        Assert.AreEqual(1, run.Pager.Stopped);
    }
}
