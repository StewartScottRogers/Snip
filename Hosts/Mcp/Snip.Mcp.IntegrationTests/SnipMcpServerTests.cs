using System.Text.Json;
using System.Text.RegularExpressions;

namespace Snip.Mcp;

/// <summary>Runs the built <c>snip-mcp</c> as a child process and talks MCP to it.</summary>
[TestClass]
public sealed class SnipMcpServerTests
{
    private const string Small = """{"arguments":["-n","1+1"]}""";

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_InitializeListAndCallFind_AnswersEachAndExitsWhenInputEnds()
    {
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);

        JsonElement initialized = await server.RequestAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""");
        await server.SendAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        JsonElement listed = await server.RequestAsync("""{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        JsonElement called = await server.RequestAsync(McpServerProcess.CreateCall(3, "snip_find", """{"arguments":["--version"]}"""));
        int exitCode = await server.EndInputAsync();

        Assert.AreEqual("snip-mcp", initialized.GetProperty("serverInfo").GetProperty("name").GetString());
        Assert.Contains("snip_find", listed.GetProperty("tools").EnumerateArray().Select(tool => tool.GetProperty("name").GetString()));
        AssertCommandRan(called);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, await server.StandardError);
    }

    // ADR-0417: the server waits for each worker to end, and would wait for ever.
    [TestMethod]
    [TestCategory("Integration")]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_StartedWithChildExitSignalIgnored_AnswersEachCallAndExitsWhenInputEnds()
    {
        using McpServerProcess server = McpServerProcess.StartWithChildExitSignalIgnored(TestContext.CancellationToken);

        AssertIsTwo(await server.RequestAsync(McpServerProcess.CreateJsonCall(1, Small)));
        AssertIsTwo(await server.RequestAsync(McpServerProcess.CreateJsonCall(2, Small)));
        Assert.AreEqual(0, await server.EndInputAsync());
    }

    // ADR-0348: more calls at once than the server runs, each with more output than it returns, and then one it answers.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_CallsThatWriteTooMuch_AreStoppedAndTheNextCallIsAnswered()
    {
        const string TooMuch = """{"arguments":["-n","range(200000)"]}""";
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);

        JsonElement before = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, Small));
        JsonElement stopped = await server.RequestAsync(McpServerProcess.CreateJsonCall(2, TooMuch));
        JsonElement next = await server.RequestAsync(McpServerProcess.CreateJsonCall(3, Small));
        HashSet<int> unanswered = [.. Enumerable.Range(100, 40)];
        await server.SendAsync(string.Join('\n', Enumerable.Range(100, 40).Select(id => McpServerProcess.CreateJsonCall(id, TooMuch))));
        for (int call = 0; call < 40; call++)
        {
            (int id, JsonElement result) = await server.ReadAnswerAsync();
            Assert.IsTrue(result.GetProperty("isError").GetBoolean(), result.GetRawText());
            Assert.IsTrue(unanswered.Remove(id), $"Call {id} was not in progress.");
        }

        JsonElement last = await server.RequestAsync(McpServerProcess.CreateJsonCall(4, Small));
        int exitCode = await server.EndInputAsync();

        Assert.IsTrue(stopped.GetProperty("isError").GetBoolean(), StandardErrorOf(stopped));
        StringAssert.Contains(StandardErrorOf(stopped), "more than 500,000 characters");
        AssertIsTwo(before);
        Assert.AreEqual(before.GetRawText(), next.GetRawText());
        Assert.AreEqual(before.GetRawText(), last.GetRawText());
        Assert.AreEqual(0, exitCode);
    }

    // ADR-0353: whichever command needs too much, only its call fails, the server stays small, and it answers the next call.
    // The runtime reads the heap limit in hexadecimal; native AOT accepts no 0x in front.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    [DataRow("snip_json", """{"arguments":["-n","[range(1000000000)]|length"]}""")]
    [DataRow("snip_json", """{"arguments":["-n","try ([range(1000000000)]|length) catch \"caught\""]}""")]
    [DataRow("snip_data", """{"arguments":["seqgen","--stop","1000000000","then","tac"]}""")]
    public async Task SnipMcp_CallThatHoldsTooMuchMemory_IsAnErrorAndTheNextCallIsAnswered(string tool, string arguments)
    {
        const long Megabyte = 1024 * 1024;
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, ("DOTNET_GCHeapHardLimit", "19000000"));

        JsonElement before = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, Small));
        JsonElement stopped = await server.RequestAsync(McpServerProcess.CreateCall(2, tool, arguments));
        JsonElement next = await server.RequestAsync(McpServerProcess.CreateJsonCall(3, Small));
        server.Process.Refresh();
        long serverPeak = server.Process.PeakWorkingSet64;
        int exitCode = await server.EndInputAsync();

        Assert.IsTrue(stopped.GetProperty("isError").GetBoolean(), StandardErrorOf(stopped));
        Assert.AreEqual(string.Empty, stopped.GetProperty("structuredContent").GetProperty("standardOutput").GetString());
        StringAssert.StartsWith(StandardErrorOf(stopped), $"{tool}: stopped, because the ");
        // The runtime is told of 400 MB, so there are at most 300 MB for all calls: the call gets the 32 MB kept for each and half of the 150 MB that are not kept.
        StringAssert.Matches(StandardErrorOf(stopped), new Regex("than the (107|[1-9]?[0-9]) MB this call was allowed"));
        AssertIsTwo(before);
        Assert.AreEqual(before.GetRawText(), next.GetRawText());
        Assert.IsLessThan(150 * Megabyte, serverPeak);
        Assert.AreEqual(0, exitCode);
    }

    // ADR-0580: with no heap limit on the server, which its workers would start with, only the call's own limit ends this.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task SnipMcp_CallThatHoldsTooMuchMemoryOfAServerWithNoHeapLimit_IsAnError()
    {
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);

        JsonElement stopped = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, """{"arguments":["-n","[range(1000000000)]|length"]}"""));
        int exitCode = await server.EndInputAsync();

        Assert.IsTrue(stopped.GetProperty("isError").GetBoolean(), StandardErrorOf(stopped));
        StringAssert.StartsWith(StandardErrorOf(stopped), "snip_json: stopped, because the ");
        StringAssert.Contains(StandardErrorOf(stopped), " MB this call was allowed");
        Assert.AreEqual(0, exitCode);
    }

    // Indented, the text grows with the square of the depth: some 200 MB from 40 KB. On one line it is short, and must be whole.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_DeeplyNestedYaml_IsAnsweredInFullOrIsAnErrorAndTheNextCallIsAnswered()
    {
        const int Levels = 9_990;
        string yaml = string.Concat(Enumerable.Repeat("{a: ", Levels)) + "1" + new string('}', Levels);
        string expected = string.Concat(Enumerable.Repeat("{\"a\": ", Levels)) + "1" + new string('}', Levels);
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, ("DOTNET_GCHeapHardLimit", "19000000"));

        JsonElement indented = await server.RequestAsync(McpServerProcess.CreateCall(1, "snip_data", $$"""{"arguments":["--iyaml","--ojson","cat"],"standardInput":"{{yaml}}"}"""));
        JsonElement oneLine = await server.RequestAsync(McpServerProcess.CreateCall(2, "snip_data", $$"""{"arguments":["--iyaml","--ojsonl","cat"],"standardInput":"{{yaml}}"}"""));
        JsonElement next = await server.RequestAsync(McpServerProcess.CreateJsonCall(3, Small));
        int exitCode = await server.EndInputAsync();

        Assert.IsTrue(indented.GetProperty("isError").GetBoolean(), StandardErrorOf(indented));
        Assert.AreEqual(string.Empty, indented.GetProperty("structuredContent").GetProperty("standardOutput").GetString());
        StringAssert.StartsWith(StandardErrorOf(indented), "snip_data: stopped, because the ");
        Assert.IsFalse(oneLine.GetProperty("isError").GetBoolean(), StandardErrorOf(oneLine));
        Assert.AreEqual(expected, oneLine.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd());
        AssertIsTwo(next);
        Assert.AreEqual(0, exitCode);
    }

    // ADR-0353: a call beside one that runs out of memory answers in full, or says that it could not.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull()
    {
        const string TooMuch = """{"arguments":["-n","[range(1000000000)]|length"]}""";
        const string Ordinary = """{"arguments":["-n","-c","[range(20000)]"]}""";
        string expected = $"[{string.Join(',', Enumerable.Range(0, 20000))}]";
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, ("DOTNET_GCHeapHardLimit", "80000000"));

        // Even calls are the ordinary ones.
        await server.SendAsync(string.Join('\n', Enumerable.Range(0, 6).Select(id => McpServerProcess.CreateJsonCall(id, id % 2 == 0 ? Ordinary : TooMuch))));
        Dictionary<int, JsonElement> results = [];
        while (results.Count < 6)
        {
            (int id, JsonElement result) = await server.ReadAnswerAsync();
            results.Add(id, result);
        }

        foreach ((int id, JsonElement result) in results)
        {
            Assert.AreEqual(id % 2 != 0, result.GetProperty("isError").GetBoolean(), StandardErrorOf(result));
            Assert.AreEqual(id % 2 == 0 ? expected : string.Empty, result.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd());
        }

        Assert.AreEqual(0, await server.EndInputAsync());
    }

    // ADR-0353: calls that take long leave the server the threads to stop, answer and start others.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_MoreLongCallsThanItsPoolHasThreads_StillStopsACallAtTheLimitAndAnswersTheNext()
    {
        const int LongCalls = 10;
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, ("DOTNET_ThreadPool_ForceMaxWorkerThreads", "8"));

        await server.SendAsync(string.Join('\n', Enumerable.Range(100, LongCalls).Select(id => McpServerProcess.CreateJsonCall(id, """{"arguments":["-n","last(range(1000000000000))"]}"""))));
        JsonElement stopped = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, """{"arguments":["-n","range(200000)"]}"""));
        JsonElement next = await server.RequestAsync(McpServerProcess.CreateJsonCall(2, Small));
        await server.SendAsync(string.Join('\n', Enumerable.Range(100, LongCalls).Select(id => $$$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{{id}}}}}""")));
        int exitCode = await server.EndInputAsync();

        Assert.IsTrue(stopped.GetProperty("isError").GetBoolean(), StandardErrorOf(stopped));
        StringAssert.Contains(StandardErrorOf(stopped), "more than 500,000 characters");
        AssertIsTwo(next);
        Assert.AreEqual(0, exitCode);
    }

    // ADR-0353: garbage is no reason to end a call. The variables stand in for a processor with a large cache, by which the
    // runtime sizes its youngest generation, and for a user who set that size. The later calls get little more than 32 MB each.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task SnipMcp_CallsThatHoldLittleButMakeMuchGarbage_AreAnsweredWithinTheSmallestShares()
    {
        const int Calls = 15;
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, ("DOTNET_GCgen0size", "10000000"), ("DOTNET_GCgen0MaxBudget", "10000000"));

        await server.SendAsync(string.Join('\n', Enumerable.Range(0, Calls).Select(id => McpServerProcess.CreateJsonCall(id, """{"arguments":["-n","last(range(5000000))"]}"""))));
        HashSet<int> answered = [];
        while (answered.Count < Calls)
        {
            (int id, JsonElement result) = await server.ReadAnswerAsync();
            Assert.IsFalse(result.GetProperty("isError").GetBoolean(), result.GetRawText());
            Assert.AreEqual("4999999", result.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd(), result.GetRawText());
            Assert.IsTrue(answered.Add(id), $"Call {id} was answered twice.");
        }

        Assert.AreEqual(0, await server.EndInputAsync());
    }

    // The worker's own settings are not the user's, and a command must not show them.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    [DataRow(null, "[null,null,null,null]")]
    [DataRow("DOTNET_GCgen0size", "[\"10000000\",null,null,null]")]
    [DataRow("DOTNET_GCgen0MaxBudget", "[null,\"10000000\",null,null]")]
    [DataRow("DOTNET_GCBreakOnOOM", "[null,null,\"10000000\",null]")]
    [DataRow("DOTNET_GCHeapHardLimit", "[null,null,null,\"10000000\"]")]
    public async Task SnipMcp_CommandThatPrintsTheEnvironment_ShowsTheServersOwn(string? usersVariable, string expected)
    {
        (string, string)[] settings = usersVariable is null ? [] : [(usersVariable, "10000000")];
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken, settings);

        JsonElement result = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, """{"arguments":["-n","-c","[$ENV.DOTNET_GCgen0size, $ENV.DOTNET_GCgen0MaxBudget, $ENV.DOTNET_GCBreakOnOOM, $ENV.DOTNET_GCHeapHardLimit]"]}"""));

        Assert.IsFalse(result.GetProperty("isError").GetBoolean(), result.GetRawText());
        Assert.AreEqual(expected, result.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd(), result.GetRawText());
    }

    // ADR-0353: the client's word ends a command that never looks at its cancellation token.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_CancelledCall_LetsTheServerEnd()
    {
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);

        await server.SendAsync(McpServerProcess.CreateJsonCall(1, """{"arguments":["-n","last(range(1000000000000))"]}"""));
        AssertIsTwo(await server.RequestAsync(McpServerProcess.CreateJsonCall(2, Small)));
        await server.SendAsync("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":1}}""");

        Assert.AreEqual(0, await server.EndInputAsync());
    }

    // ADR-0353, ADR-0439: as many calls as the server runs at once, none of which ends by itself. A call more is refused until one of them gives its place back.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_EveryPlaceTakenByAnEndlessJqProgram_CancellingThemGivesTheirPlacesBack()
    {
        string[] programs = ["def f: f; f", "try last(repeat(1)) catch 1", "last(repeat(1)) // 1", """\"a\" * 60 + \"b\" | test(\"^(a+)+$\")"""];
        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);

        await server.SendAsync(string.Join('\n', Enumerable.Range(100, 16).Select(id => McpServerProcess.CreateJsonCall(id, $$$"""{"arguments":["-n","{{{programs[id % programs.Length]}}}"]}"""))));
        JsonElement refused = await server.RequestAsync(McpServerProcess.CreateJsonCall(1, Small));
        await server.SendAsync(string.Join('\n', Enumerable.Range(100, 16).Select(id => $$$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{{id}}}}}""")));
        JsonElement answer = refused;
        for (int id = 2; answer.GetProperty("isError").GetBoolean(); id++)
        {
            answer = await server.RequestAsync(McpServerProcess.CreateJsonCall(id, Small));
        }

        Assert.IsTrue(refused.GetProperty("isError").GetBoolean());
        AssertIsTwo(answer);
        Assert.AreEqual(0, await server.EndInputAsync());
    }

    private static string? StandardErrorOf(JsonElement result) => result.GetProperty("structuredContent").GetProperty("standardError").GetString();

    private static void AssertIsTwo(JsonElement result)
    {
        Assert.IsFalse(result.GetProperty("isError").GetBoolean(), StandardErrorOf(result));
        Assert.AreEqual("2", result.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd());
    }

    // What snip find prints is its own tests' business; here it only has to have run and answered in the result's shape.
    private static void AssertCommandRan(JsonElement result)
    {
        JsonElement structured = result.GetProperty("structuredContent");
        Assert.IsFalse(result.GetProperty("isError").GetBoolean(), StandardErrorOf(result));
        Assert.AreEqual(JsonValueKind.Number, structured.GetProperty("exitCode").ValueKind);
        Assert.AreNotEqual(string.Empty, structured.GetProperty("standardOutput").GetString() + structured.GetProperty("standardError").GetString());
    }
}
