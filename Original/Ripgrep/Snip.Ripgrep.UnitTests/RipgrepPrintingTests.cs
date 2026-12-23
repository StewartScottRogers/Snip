using System.Text;
using Snip.Command.Abstractions;
using Snip.Ripgrep.Searching;

namespace Snip.Ripgrep;

/// <summary>Pins when a search prints what it finds, and what is left when it cannot go on (ADR-0317). Every expected text was measured on rg 16.0.0.</summary>
[TestClass]
public sealed class RipgrepPrintingTests : IDisposable
{
    private static readonly string Filler = string.Concat(Enumerable.Repeat("filler\n", 10_000));

    private readonly RipgrepFixture fixture = new();
    private readonly MemoryStream printed = new();

    private string Printed => Encoding.UTF8.GetString(printed.ToArray());

    public void Dispose()
    {
        fixture.Dispose();
        printed.Dispose();
    }

    [TestMethod]
    [DataRow("hello", "a hello\n")]
    [DataRow("--line-buffered hello", "a hello\n")]
    [DataRow("-n -A1 -H --heading hello", "<stdin>\n1:a hello\n")]
    [DataRow("--color=always hello", "a \e[0m\e[1m\e[31mhello\e[0m\n")]
    [DataRow("--passthru zzz", "a hello\n")]
    [DataRow("--block-buffered hello", "")]
    [DataRow("-c hello", "")]
    [DataRow("-U hel(.|\\n)o", "")]
    public void Run_StandardInputThatHasNotEnded_HasPrintedTheLinesReadSoFar(string arguments, string expected)
    {
        LiveInput input = new(() => Printed, null, "a hello\n", "b hello\n");

        _ = Run(arguments, input);

        Assert.AreEqual(expected, input.PrintedBeforeRead[2]);
        Assert.AreNotEqual(expected, Printed);
    }

    [TestMethod]
    public void Run_JsonOfStandardInputThatHasNotEnded_HasPrintedTheMatch()
    {
        LiveInput input = new(() => Printed, null, "a hello\n");

        _ = Run("--json hello", input);

        StringAssert.Contains(input.PrintedBeforeRead[^1], "{\"type\":\"match\"");
    }

    [TestMethod]
    [DataRow("hi\n", "hi\n", DisplayName = "a line of three bytes, which are looked at for a byte-order mark")]
    [DataRow("h\n", "", DisplayName = "a line of two bytes waits for a third, as in rg")]
    public void Run_ShortFirstLine_IsPrintedWhenRgPrintsIt(string line, string expected)
    {
        LiveInput input = new(() => Printed, null, line);

        _ = Run("h", input);

        Assert.AreEqual(expected, input.PrintedBeforeRead[1]);
        Assert.AreEqual(line, Printed);
    }

    [TestMethod]
    public void Run_TypedStandardInput_IsSearchedLineByLine()
    {
        using StringWriter output = new();
        TypedLines input = new(output, "a hello\n", "caf\u00e9 \ud83d", "\ude00 hello\n");

        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(["hello", "-"], input, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a hello\n", input.PrintedBeforeRead[1]);
        Assert.AreEqual("a hello\ncaf\u00e9 \U0001F600 hello\n", output.ToString());
    }

    [TestMethod]
    [DataRow("-l hello", 0, "<stdin>\n")]
    [DataRow("-q hello", 0, "")]
    [DataRow("-m2 hello", 0, "a hello\na hello\n")]
    [DataRow("-m1 -A1 hello", 0, "a hello\na hello\n")]
    [DataRow("--max-bytes 8 hello", 0, "a hello\n")]
    public void Run_StandardInputThatNeverEnds_EndsWhenEnoughIsKnown(string arguments, int exitCode, string expected)
    {
        using EndlessInput input = new("a hello\n");

        RunResult result = Run(arguments, input);

        Assert.AreEqual(new RunResult(exitCode, expected, string.Empty), result);
    }

    [TestMethod]
    [DataRow("hello", "one hello\n")]
    [DataRow("--stats hello", "one hello\n\n0 matches\n0 matched lines\n0 files contained matches\n0 files searched\n0 bytes printed\n0 bytes searched\n")]
    [DataRow("-c hello", "")]
    [DataRow("--files-without-match hello", "")]
    [DataRow("--files-without-match zzz", "")]
    [DataRow("-q --files-without-match hello", "")]
    [DataRow("-C1 hello", "one hello\nfiller\n")]
    public void Run_InputThatFailsInTheMiddle_KeepsTheLinesAndExits2(string arguments, string expected)
    {
        RunResult result = Run(arguments, new LiveInput(() => string.Empty, new IOException("broken"), "one hello\n" + Filler));

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "rg: <stdin>: ");
        Assert.AreEqual(expected, result.Output.Split("0.0", 2)[0]);
    }

    [TestMethod]
    public void Run_JsonOfInputThatFailsInTheMiddle_KeepsTheMatchesWithoutAnEndAndCountsNothing()
    {
        RunResult result = Run("--json hello", new LiveInput(() => string.Empty, new IOException("broken"), "one hello\n" + Filler));

        string[] types = [.. result.Output.TrimEnd('\n').Split('\n').Select(line => line[..15])];
        Assert.AreEqual(2, result.ExitCode);
        CollectionAssert.AreEqual(new[] { "{\"type\":\"begin\"", "{\"type\":\"match\"", "{\"data\":{\"elaps" }, types);
        StringAssert.Contains(result.Output, "\"bytes_printed\":0,\"bytes_searched\":0,");
    }

    [TestMethod]
    public void Run_InputWithANulThatFailsLater_SaysNothingOfTheNul()
    {
        RunResult result = Run("hello", new LiveInput(() => string.Empty, new IOException("broken"), "one hello\n" + Filler + "\0\n" + Filler));

        Assert.AreEqual((2, "one hello\n"), (result.ExitCode, result.Output));
    }

    [TestMethod]
    public void Run_InputWithANulAfterAPrintedMatch_EndsWithTheMessage()
    {
        const string Message = "binary file matches (found \"\\0\" byte around offset 70010)\n";
        string text = "one hello\n" + Filler + "\0\n" + Filler + "two hello\n";

        Assert.AreEqual(new RunResult(0, "one hello\n" + Message, string.Empty), Run("hello", new LiveInput(() => string.Empty, null, text)));
        printed.SetLength(0);
        Assert.AreEqual(new RunResult(0, "one hello\nfiller\n--\n" + Message, string.Empty), Run("-C1 hello", new LiveInput(() => string.Empty, null, text)));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("-j2 ")]
    public void Run_TimeLimitThatRunsOutAfterAMatch_KeepsTheMatch(string threads)
    {
        fixture.Write("slow.txt", "bbb\n" + new string('a', 40) + "b\nbbb\n");
        fixture.Environment = fixture.Environment with { BacktrackingLimit = TimeSpan.FromMilliseconds(50) };

        RunResult result = fixture.Run(threads + "-I -P ^bbb|(a+)+$ slow.txt slow.txt");

        const string Error = "rg: slow.txt: PCRE2: error matching: match limit exceeded\n";
        Assert.AreEqual(new RunResult(2, "bbb\nbbb\n", Error + Error), result);
    }

    [TestMethod]
    public void Run_LargeFile_IsPrintedInBlocksAsItIsSearched()
    {
        fixture.Write("large.txt", string.Concat(Enumerable.Repeat("a hello\n", 5_000)));
        BlockSizes output = new();
        using StreamWriter writer = new(output);

        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(["hello", "large.txt"], TextReader.Null, writer, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        CollectionAssert.AreEqual(new[] { 8192, 8192, 8192, 8192, 7232 }, output.Sizes);
    }

    [TestMethod]
    [DataRow("--line-buffered hello docs/readme.md src/sub/deep.txt -j1 -I", false)]
    [DataRow("hello docs/readme.md src/sub/deep.txt -j1 -I -N --color=never --no-heading", true)]
    public void Run_LineBufferedOrToATerminal_WritesEachLine(string arguments, bool isTerminal)
    {
        fixture.Environment = fixture.Environment with { OutputIsTerminal = _ => isTerminal };
        BlockSizes output = new();
        using StreamWriter writer = new(output);

        _ = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(arguments.Split(' '), TextReader.Null, writer, TextWriter.Null, CancellationToken.None));

        CollectionAssert.AreEqual(new[] { 18, 6 }, output.Sizes);
    }

    [TestMethod]
    public void Run_SeveralThreads_WriteEachFileWhole()
    {
        string lines = string.Concat(Enumerable.Repeat("hello\n", 5_000));
        foreach (int file in Enumerable.Range(0, 8))
        {
            fixture.Write($"many/{file}.txt", lines);
        }

        string[] output = fixture.Run("--line-buffered --heading hello many").Output.Split("\n\n");

        Assert.HasCount(8, output);
        Assert.IsTrue(output.All(file => file.TrimEnd('\n').Split('\n').Skip(1).Count(line => line == "hello") == 5_000));
    }

    [TestMethod]
    [DataRow("hello", 0, DisplayName = "gone before the first match")]
    [DataRow("hello", 1, DisplayName = "gone after it")]
    [DataRow("--line-buffered hello", 0, DisplayName = "--line-buffered")]
    [DataRow("--passthru zzz", 0, DisplayName = "nothing matched")]
    public void Run_ReaderGoesWhileEndlessInputMatches_StopsReadingAndExits1(string arguments, int writesRead)
    {
        using EndlessInput input = new("a hello\n", linesPerRead: 1);

        Assert.AreEqual((1, string.Empty), RunUntilReaderGoes(arguments, input, writesRead));
    }

    [TestMethod]
    [DataRow("hello", 0)]
    [DataRow("--line-buffered hello", 1)]
    [DataRow("--passthru zzz", 1)]
    public void Run_ReaderGoneButAllOutputFitsInABlock_ExitsAsRgDoes(string arguments, int exitCode)
    {
        using LiveInput input = new(() => string.Empty, null, "a hello\n", "b hello\n");

        Assert.AreEqual((exitCode, string.Empty), RunUntilReaderGoes(arguments, input, writesRead: 0));
    }

    private (int ExitCode, string Error) RunUntilReaderGoes(string arguments, Stream input, int writesRead)
    {
        using StreamReader reader = new(input);
        using StreamWriter output = new(new PipeReadFor(writesRead));
        using StringWriter error = new();
        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation([.. arguments.Split(' '), "-"], reader, output, error, CancellationToken.None));
        return (exitCode, error.ToString());
    }

    private RunResult Run(string arguments, Stream input)
    {
        using StreamReader reader = new(input);
        using StreamWriter output = new(printed, leaveOpen: true);
        using StringWriter error = new();
        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation([.. arguments.Split(' '), "-"], reader, output, error, CancellationToken.None));
        return new RunResult(exitCode, Printed, error.ToString());
    }

    /// <summary>A console whose user types a line for each read.</summary>
    private sealed class TypedLines(TextWriter output, params string[] lines) : TextReader
    {
        private int next;

        public List<string> PrintedBeforeRead { get; } = [];

        public override int Read(char[] buffer, int index, int count)
        {
            PrintedBeforeRead.Add(output.ToString()!);
            if (next == lines.Length)
            {
                return 0;
            }

            string line = lines[next++];
            line.CopyTo(0, buffer, index, line.Length);
            return line.Length;
        }
    }

    /// <summary>An input that gives the same line for ever.</summary>
    private sealed class EndlessInput(string line, int linesPerRead = 100) : MemoryStream
    {
        private readonly byte[] block = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat(line, linesPerRead)));
        private int position;

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            int copied = Math.Min(buffer.Length, block.Length - position);
            block.AsSpan(position, copied).CopyTo(buffer);
            position = (position + copied) % block.Length;
            return copied;
        }
    }

    /// <summary>Notes how many bytes each write has.</summary>
    private sealed class BlockSizes : MemoryStream
    {
        public List<int> Sizes { get; } = [];

        public override void Write(ReadOnlySpan<byte> buffer) => Sizes.Add(buffer.Length);
    }
}
