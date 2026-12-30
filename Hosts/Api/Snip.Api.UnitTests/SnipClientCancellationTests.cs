using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Api;

/// <summary>A cancelled run throws, whatever the command, and stops reading its standard input (ADR-0587).</summary>
[TestClass]
public sealed class SnipClientCancellationTests
{
    private DirectoryInfo directory = null!;

    public required TestContext TestContext { get; init; }

    [TestInitialize]
    public void CreateFixture() => directory = Directory.CreateTempSubdirectory("snip-api-cancel-");

    [TestCleanup]
    public void DeleteFixture() => directory.Delete(recursive: true);

    [TestMethod]
    public async Task RunAsync_EveryCommandWithACancelledToken_Throws()
    {
        SnipClient client = SnipClients.CreateDefault();

        foreach (ISnipCommand command in CommandCatalogue.All)
        {
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => client.RunAsync([command.Name, "--version"], cancellationToken: new CancellationToken(canceled: true)),
                command.Name);
        }
    }

    [TestMethod]
    [DataRow(new[] { "csv", "csvcut", "-c", "1" }, "a,b\n1,2\n", DisplayName = "csv")]
    [DataRow(new[] { "duplicates" }, "a\nb\n", DisplayName = "duplicates")]
    [DataRow(new[] { "list" }, "..\n", DisplayName = "list")]
    [DataRow(new[] { "search", "a" }, "a\n", DisplayName = "search of standard input")]
    public async Task RunAsync_WithStandardInputAndACancelledToken_Throws(string[] arguments, string standardInput) =>
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => SnipClients.CreateDefault().RunAsync(arguments, standardInput, new CancellationToken(canceled: true)));

    [TestMethod]
    [Timeout(120_000)]
    [DataRow(new[] { "csv", "csvcut", "-c", "1" }, DisplayName = "csv")]
    [DataRow(new[] { "duplicates" }, DisplayName = "duplicates")]
    [DataRow(new[] { "list" }, DisplayName = "list")]
    [DataRow(new[] { "search", "a" }, DisplayName = "search of standard input")]
    public async Task RunAsync_CancelledWhileItReadsStandardInput_ThrowsAndReadsNoMore(string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        CancellingReader input = new(cancelling);
        SnipClient client = new(CommandCatalogue.All) { ReadPipedText = _ => input };

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.RunAsync(arguments, "replaced", cancelling.Token));

        Assert.AreEqual(1, input.Reads);
    }

    [TestMethod]
    public async Task RunAsync_DataInPlaceWithACancelledToken_LeavesTheFileAsItWas()
    {
        string file = Path.Join(directory.FullName, "rows.csv");
        await File.WriteAllTextAsync(file, "a\n1\n", TestContext.CancellationToken);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => SnipClients.CreateDefault().RunAsync(["data", "-I", "--csv", "put", "$b=2", file], cancellationToken: new CancellationToken(canceled: true)));

        Assert.AreEqual("a\n1\n", await File.ReadAllTextAsync(file, TestContext.CancellationToken));
    }

    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_CsvsqlCancelledWhileItReadsWhatItInserts_LeavesTheDatabaseAsItWas()
    {
        string database = Path.Join(directory.FullName, "rows.db");
        string[] arguments = ["csv", "csvsql", "--db", "sqlite:///" + database, "--insert", "--overwrite"];
        SnipResult first = await SnipClients.CreateDefault().RunAsync(arguments, "a,b\n1,2\n", TestContext.CancellationToken);
        Assert.AreEqual(0, first.ExitCode, first.StandardError);
        byte[] before = await File.ReadAllBytesAsync(database, TestContext.CancellationToken);
        using CancellationTokenSource cancelling = new();
        SnipClient client = new(CommandCatalogue.All) { ReadPipedText = _ => new CancellingReader(cancelling) };

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.RunAsync(arguments, "replaced", cancelling.Token));

        CollectionAssert.AreEqual(before, await File.ReadAllBytesAsync(database, TestContext.CancellationToken));
        Assert.HasCount(1, directory.GetFiles());
    }

    [TestMethod]
    [DataRow(false, DisplayName = "it ends with an exit code")]
    [DataRow(true, DisplayName = "it fails")]
    public async Task RunAsync_CancelledWhileACommandIgnoresTheToken_Throws(bool fails)
    {
        using CancellationTokenSource cancelling = new();
        SnipClient client = new([new DeafCommand(cancelling, fails)]);

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.RunAsync(["deaf"], cancellationToken: cancelling.Token));
    }

    [TestMethod]
    public async Task RunAsync_ACommandFailsInARunNobodyCancelled_ThrowsItsFailure()
    {
        SnipClient client = new([new DeafCommand(null, fails: true)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.RunAsync(["deaf"], cancellationToken: TestContext.CancellationToken));
    }

    // A command that never looks at the token, during whose run the caller cancels.
    private sealed class DeafCommand(CancellationTokenSource? cancelling, bool fails) : ISnipCommand
    {
        public string Name => "deaf";

        public string Summary => Name;

        public UpstreamReference Upstream { get; } = new("none", new Uri("https://example.com/"));

        public int Run(SnipInvocation invocation)
        {
            cancelling?.Cancel();
            return fails ? throw new InvalidOperationException() : 0;
        }
    }

    // Gives a few characters of an input without end, and cancels the run at the first read.
    private sealed class CancellingReader(CancellationTokenSource cancelling) : TextReader
    {
        private int reads;

        public int Reads => Volatile.Read(ref reads);

        public override int Peek() => 'a';

        public override int Read(char[] buffer, int index, int count)
        {
            Interlocked.Increment(ref reads);
            "a\n".CopyTo(buffer.AsSpan(index, count));
            cancelling.Cancel();
            return 2;
        }
    }
}
