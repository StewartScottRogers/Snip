using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares how far <c>head</c> lets the input be read with the pinned mlr 6.24.0: finite inputs of a size that mlr reads whole in every run, and
/// standard input that never ends, where both must end by themselves (ADR-0345).
/// </summary>
/// <remarks>
/// Past some 2,000 records the place where mlr stops an input differs from run to run, so no case here counts records there. The exceptions are a list of
/// records, which mlr always reads whole, and chains whose <c>head</c> stops nothing.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerHeadDifferentialTests
{
    private const string Count = "@c+=1;emit $*;end{emit @c}";

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("x.dkvp", Lines("a=1,b=x\n", 1_000))
        .AddFile("x.csv", "a,b\n" + Lines("1,x\n", 999))
        .AddFile("x.tsv", "a\tb\n" + Lines("1\tx\n", 999))
        .AddFile("x.pprint", "a b\n" + Lines("1 x\n", 999))
        .AddFile("x.nidx", Lines("1 x\n", 1_000))
        .AddFile("x.xtab", Lines("a 1\nb x\n\n", 1_000))
        .AddFile("x.jsonl", Lines("{\"a\":1}\n", 999))
        .AddFile("x.md", "| a |\n| --- |\n" + Lines("| 1 |\n", 998))
        .AddFile("x.yaml", Lines("a: 1\n---\n", 990))
        .AddFile("list.json", "[{\"a\":1}" + Lines(",\n{\"a\":1}", 19_999) + "]\n")
        .AddFile("list.yaml", Lines("- a: 1\n", 20_000))
        .AddFile("large.dkvp", Lines("a=1,b=x\n", 20_000))
        .AddFile("small.dkvp", Lines("a=1,b=x\n", 499))
        .AddFile("bad.csv", "a,b\n" + Lines("1,x\n", 700) + "1,2,3\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("dkvp", "x.dkvp")]
    [DataRow("csv", "x.csv")]
    [DataRow("csvlite", "x.csv")]
    [DataRow("tsv", "x.tsv")]
    [DataRow("pprint", "x.pprint")]
    [DataRow("nidx", "x.nidx")]
    [DataRow("xtab", "x.xtab")]
    [DataRow("json", "x.jsonl")]
    [DataRow("markdown", "x.md")]
    [DataRow("yaml", "x.yaml")]
    public Task Run_PutCountsBeforeHead_MatchesMlr(string format, string file) =>
        this.AssertMatchesAsync("-i", format, "--ojsonl", "put", "-q", Count, "then", "head", "-n", "1", "then", "put", "$n=NR", file);

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("filter", "-q", "true;" + Count, "then", "head", "-n", "1", "x.dkvp")]
    [DataRow("put", "end{print NR.\":\".FNR.\":\".FILENAME}", "then", "head", "-n", "1", "x.dkvp")]
    [DataRow("head", "-n", "1", "then", "put", "end{print NR.\":\".FNR.\":\".FILENUM}", "x.dkvp")]
    [DataRow("put", "-q", "tee > \"out\", $*;emit $*", "then", "head", "-n", "1", "x.dkvp")]
    [DataRow("put", "-q", "print > \"out\", NR;emit $*", "then", "head", "-n", "1", "x.dkvp")]
    [DataRow("put", "-q", Count, "then", "head", "-n", "4", "then", "head", "-n", "2", "x.dkvp")]
    [DataRow("head", "-n", "4", "then", "tee", "out", "then", "head", "-n", "1", "large.dkvp")]
    [DataRow("put", "-q", Count, "then", "tee", "out", "then", "head", "-n", "1", "large.dkvp")]
    [DataRow("put", "-q", Count, "then", "head", "-n", "1", "-g", "a", "large.dkvp")]
    [DataRow("put", "-q", Count, "then", "nothing", "large.dkvp")]
    [DataRow("head", "-n", "1", "then", "nothing", "large.dkvp")]
    [DataRow("head", "-n", "1", "then", "put", "-q", "end{print NR.\":\".FILENUM}", "small.dkvp", "small.dkvp", "small.dkvp")]
    [DataRow("head", "-n", "1", "large.dkvp", "large.dkvp", "missing")]
    [DataRow("--icsv", "--ojsonl", "head", "-n", "1", "bad.csv")]
    [DataRow("--ijson", "--ojsonl", "head", "-n", "1", "then", "put", "-q", "end{print NR}", "list.json")]
    [DataRow("--iyaml", "--ojsonl", "head", "-n", "1", "then", "put", "-q", "end{print NR}", "list.yaml")]
    public Task Run_AroundHead_MatchesMlr(params string[] arguments) => this.AssertMatchesAsync(arguments);

    /// <summary>
    /// <c>-I</c>, where mlr stops reading a large file early too: what replaces the file does not depend on that here.
    /// </summary>
    [TestMethod]
    [Timeout(120_000)]
    [DataRow("-I", "head", "-n", "1", "large.dkvp", "small.dkvp")]
    [DataRow("-I", "head", "-n", "19999", "large.dkvp")]
    [DataRow("-I", "put", "-q", Count, "then", "head", "-n", "1", "x.dkvp")]
    [DataRow("-I", "tee", "out", "then", "head", "-n", "1", "large.dkvp")]
    public Task Run_InPlace_MatchesMlr(params string[] arguments) => this.AssertMatchesAsync(arguments);

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("a=1\n", new[] { "head", "-n", "1" }, DisplayName = "dkvp")]
    [DataRow("a=1\n", new[] { "put", "-q", "@c+=1;emit $*", "then", "head", "-n", "1" }, DisplayName = "put before head")]
    [DataRow("a=1\n", new[] { "head", "-n", "2", "then", "tac" }, DisplayName = "tac after head")]
    [DataRow("a=1\n", new[] { "head", "-n", "4", "then", "head", "-n", "1" }, DisplayName = "two heads")]
    [DataRow("a=1\n", new[] { "head", "-n", "4", "then", "tee", "out", "then", "head", "-n", "1" }, DisplayName = "tee after the first head")]
    [DataRow("a=1\n", new[] { "head", "-n", "1", "then", "nothing" }, DisplayName = "nothing after head")]
    [DataRow("a=1\n", new[] { "--records-per-batch", "1", "head", "-n", "1" }, DisplayName = "batches of one")]
    [DataRow("1\n", new[] { "--icsv", "--implicit-csv-header", "--ojson", "head", "-n", "1" }, DisplayName = "csv")]
    [DataRow("1\n", new[] { "--itsv", "--ojson", "head", "-n", "1" }, DisplayName = "tsv")]
    [DataRow("1\n", new[] { "--ipprint", "--ojson", "head", "-n", "1" }, DisplayName = "pprint")]
    [DataRow("{\"a\":1}\n", new[] { "--json", "head", "-n", "1" }, DisplayName = "json")]
    [DataRow("a 1\n\n", new[] { "--ixtab", "--ojson", "head", "-n", "1" }, DisplayName = "xtab")]
    [DataRow("a: 1\n---\n", new[] { "--iyaml", "--ojson", "head", "-n", "1" }, DisplayName = "yaml")]
    public async Task Run_StandardInputNeverEnds_EndsAsMlr(string repeated, string[] arguments)
    {
        ProcessResult result = await MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, new FixtureTreeBuilder().AddFile("unused", ""), new EndlessInputRunner(repeated), arguments);

        Assert.AreEqual(0, result.ExitCode);
    }

    /// <summary>
    /// With no <c>head</c>, what ends the run is that nothing reads its output any more: exit code 1 on Windows, 141 elsewhere. Only snip is run, as mlr on
    /// Windows writes its message and then does not end (measured).
    /// </summary>
    [TestMethod]
    [Timeout(120_000)]
    public async Task Run_StandardInputNeverEndsAndOutputIsClosed_Ends()
    {
        EndlessInputRunner runner = new("a=1\n") { ClosesOutput = true };
        string snip = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");
        ProcessCommand command = new(snip, ["data", "cat"], AppContext.BaseDirectory) { Environment = new Dictionary<string, string?> { ["MLRRC"] = "__none__" } };

        ProcessResult result = await runner.RunAsync(command, this.TestContext.CancellationToken);

        Assert.AreEqual(OperatingSystem.IsWindows() ? 1 : 141, result.ExitCode);
    }

    private static string Lines(string line, int count) => new StringBuilder().Insert(0, line, count).ToString();

    private Task<ProcessResult> AssertMatchesAsync(params string[] arguments) =>
        MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, Files, new ChildProcessRunner(), arguments);

    /// <summary>Runs a program with standard input that repeats a text until the program ends, and kills it, with all it started, when it has not ended in time.</summary>
    /// <param name="repeated">The text.</param>
    private sealed class EndlessInputRunner(string repeated) : IProcessRunner
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(45);

        private readonly byte[] block = Encoding.UTF8.GetBytes(Lines(repeated, 1_000));

        /// <summary>Gets a value indicating whether the program's output is closed once some of it has been read.</summary>
        public bool ClosesOutput { get; init; }

        public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(Limit);
            using Process process = new() { StartInfo = StartInfo(command) };
            process.Start();
            try
            {
                using MemoryStream output = new();
                using MemoryStream error = new();
                await Task.WhenAll(
                    this.WriteUntilClosedAsync(process.StandardInput.BaseStream, limit.Token),
                    this.ReadOutputAsync(process.StandardOutput.BaseStream, output, limit.Token),
                    process.StandardError.BaseStream.CopyToAsync(error, limit.Token),
                    process.WaitForExitAsync(limit.Token));
                return new ProcessResult(process.ExitCode, output.ToArray(), error.ToArray());
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
        }

        private static ProcessStartInfo StartInfo(ProcessCommand command)
        {
            ProcessStartInfo start = new(command.ExecutablePath, command.Arguments)
            {
                WorkingDirectory = command.WorkingDirectory,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach ((string name, string? value) in command.Environment)
            {
                start.Environment[name] = value;
            }

            return start;
        }

        private async Task WriteUntilClosedAsync(Stream input, CancellationToken cancellation)
        {
            try
            {
                while (true)
                {
                    await input.WriteAsync(this.block, cancellation);
                }
            }
            catch (IOException)
            {
                // The program has ended, or reads no more.
            }
        }

        private async Task ReadOutputAsync(Stream source, MemoryStream output, CancellationToken cancellation)
        {
            if (!this.ClosesOutput)
            {
                await source.CopyToAsync(output, cancellation);
                return;
            }

            await source.ReadExactlyAsync(new byte[4], cancellation);
            await source.DisposeAsync();
        }
    }
}
