using System.Text;
using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

[TestClass]
public sealed class SnipMcpHostTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task RunAsync_ToolsList_OffersEveryCommandAndEndsWithSuccess()
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""" + "\n"));
        using MemoryStream output = new();
        using StringWriter error = new();

        int exitCode = await SnipMcpHost.RunAsync(input, output, error, CreateRunner(), TestContext.CancellationToken);

        JsonElement tools = JsonElement.Parse(output.ToArray()).GetProperty("result").GetProperty("tools");
        string[] expected = [.. CommandCatalogue.All.Select(command => $"snip_{command.Name}")];
        string?[] actual = [.. tools.EnumerateArray().Select(tool => tool.GetProperty("name").GetString())];
        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        CollectionAssert.AreEqual(expected, actual);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    // ADR-0183: an agent's call may read a database file, never create or change one, and the tool says so.
    [TestMethod]
    public async Task RunAsync_CsvsqlOnADatabaseFile_IsRefusedAndDescribed()
    {
        string path = Path.Join(Path.GetTempPath(), $"snip-mcp-{Guid.NewGuid():N}.db");
        string url = JsonSerializer.Serialize($"sqlite:///{path}");
        using MemoryStream input = new(Encoding.UTF8.GetBytes(
            """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""" + "\n"
            + """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"snip_csv","arguments":{"arguments":["csvsql","--db",URL,"--insert"],"standardInput":"a,b\nx,z\n"}}}""".Replace("URL", url, StringComparison.Ordinal) + "\n"));
        using MemoryStream output = new();

        await SnipMcpHost.RunAsync(input, output, TextWriter.Null, CreateRunner(), TestContext.CancellationToken);

        string[] answers = Encoding.UTF8.GetString(output.ToArray()).Split('\n');
        StringAssert.Contains(answers[0], "never create or change a database file");
        StringAssert.Contains(answers[1], "attempt to write a readonly database");
        Assert.IsFalse(File.Exists(path));
    }

    // BL-482: --debug tells an agent the same as it tells at a terminal.
    [TestMethod]
    public async Task RunAsync_SearchWithDebug_AnswersWithTheCommandsStandardError()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-mcp-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(directory.FullName, ".hidden"), "hello\n", TestContext.CancellationToken);
            string[] arguments = ["--debug", "-j1", "hello", directory.FullName];
            using StringWriter expected = new();
            CommandCatalogue.All.Single(command => command.Name == "search").Run(new SnipInvocation(arguments, TextReader.Null, TextWriter.Null, expected, TestContext.CancellationToken));
            using MemoryStream input = new(Encoding.UTF8.GetBytes(
                """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"snip_search","arguments":{"arguments":ARGUMENTS}}}""".Replace("ARGUMENTS", JsonSerializer.Serialize(arguments), StringComparison.Ordinal) + "\n"));
            using MemoryStream output = new();

            await SnipMcpHost.RunAsync(input, output, TextWriter.Null, CreateRunner(), TestContext.CancellationToken);

            string? answered = JsonElement.Parse(output.ToArray()).GetProperty("result").GetProperty("structuredContent").GetProperty("standardError").GetString();
            StringAssert.Contains(answered, "Ignore(IgnoreMatch(Hidden))\n");
            Assert.AreEqual(expected.ToString(), answered);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    // ADR-0213: no tool writes a file or runs a program, and each says so.
    [TestMethod]
    public async Task RunAsync_CallThatRunsAProgram_IsRefusedAndEveryToolSaysItOnlyReads()
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes(
            """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""" + "\n"
            + """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"snip_data","arguments":{"arguments":["-n","put","end{print system(\"echo ran\")}"]}}}""" + "\n"));
        using MemoryStream output = new();

        await SnipMcpHost.RunAsync(input, output, TextWriter.Null, CreateRunner(), TestContext.CancellationToken);

        string[] answers = Encoding.UTF8.GetString(output.ToArray()).Split('\n');
        foreach (JsonElement tool in JsonElement.Parse(answers[0]).GetProperty("result").GetProperty("tools").EnumerateArray())
        {
            StringAssert.Contains(tool.GetProperty("description").GetString(), "never writes a file or starts a program");
        }

        JsonElement result = JsonElement.Parse(answers[1]).GetProperty("result").GetProperty("structuredContent");
        Assert.AreEqual(2, result.GetProperty("exitCode").GetInt32());
        Assert.AreEqual(string.Empty, result.GetProperty("standardOutput").GetString());
        StringAssert.Contains(result.GetProperty("standardError").GetString(), "running 'echo ran' is not allowed here");
    }

    [TestMethod]
    public async Task RunAsync_OutputCannotBeWritten_SaysSoAndReturnsStreamFailure()
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":1,"method":"ping"}""" + "\n"));
        using BrokenOutputStream output = new();
        using StringWriter error = new() { NewLine = "\n" };

        int exitCode = await SnipMcpHost.RunAsync(input, output, error, CreateRunner(), TestContext.CancellationToken);

        Assert.AreEqual(SnipMcpHost.StreamFailureExitCode, exitCode);
        Assert.AreEqual("snip-mcp: The pipe is broken.\n", error.ToString());
    }

    // The real commands and messages, without the process around them.
    private static CallWorkerRunner CreateRunner() =>
        new(new CallMemoryBudget(() => CallMemoryBudget.MaximumShare, calls: 1), new ReadyCallWorkers(() => InProcessCallWorker.Serving(new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects))), TimeProvider.System);

    private sealed class BrokenOutputStream : MemoryStream
    {
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("The pipe is broken.");
    }
}
