using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

[TestClass]
public sealed class SnipToolCatalogueTests
{
    private static readonly FakeCommand s_echo = new((_, invocation) =>
    {
        invocation.Output.Write(string.Join('|', invocation.Arguments));
        invocation.Error.Write(invocation.Input.ReadToEnd());
        return 7;
    });

    [TestMethod]
    public void ListTools_CommandCatalogue_ListsOneToolPerCommandInOrder()
    {
        IReadOnlyList<SnipTool> tools = new SnipToolCatalogue(CommandCatalogue.All).ListTools();

        CollectionAssert.AreEqual(
            CommandCatalogue.All.Select(command => "snip_" + command.Name).ToArray(),
            tools.Select(tool => tool.Name).ToArray());
    }

    [TestMethod]
    public void ListTools_IsPortedIsFalse_DescribesTheCommandAsNotYetPorted()
    {
        SnipTool tool = new SnipToolCatalogue([new FakeCommand(FailBecauseTheCommandRan) { IsPorted = false }]).ListTools().Single();

        Assert.AreEqual("snip_sample", tool.Name);
        Assert.AreEqual("Do a sample thing. Not yet ported from upstream: every call fails.", tool.Description);
    }

    [TestMethod]
    public void ListTools_IsPortedIsTrue_NamesTheUpstreamWhoseOptionsTheCommandTakes()
    {
        SnipTool tool = new SnipToolCatalogue([new FakeCommand(FailBecauseTheCommandRan) { IsPorted = true }]).ListTools().Single();

        Assert.AreEqual(
            "Do a sample thing. Takes upstream's own command-line options and returns its exit code, standard output and standard error.",
            tool.Description);
    }

    [TestMethod]
    public void ListTools_PortedAndNotYetPortedCommands_RunsNeither()
    {
        int runs = 0;
        int CountRun(ISnipCommand command, SnipInvocation invocation) => ++runs;

        IReadOnlyList<SnipTool> tools = new SnipToolCatalogue(
            [new FakeCommand(CountRun) { IsPorted = true }, new FakeCommand(CountRun) { IsPorted = false }]).ListTools();

        Assert.HasCount(2, tools);
        Assert.AreEqual(0, runs);
    }

    [TestMethod]
    public void ListTools_InputSchema_TakesAnArrayOfStringsAndStandardInputOnly()
    {
        JsonElement schema = new SnipToolCatalogue([s_echo]).ListTools().Single().InputSchema;

        JsonElement properties = schema.GetProperty("properties");
        Assert.AreEqual("object", schema.GetProperty("type").GetString());
        Assert.IsFalse(schema.GetProperty("additionalProperties").GetBoolean());
        CollectionAssert.AreEqual(
            new[] { "arguments", "standardInput" },
            properties.EnumerateObject().Select(property => property.Name).ToArray());
        Assert.AreEqual("array", properties.GetProperty("arguments").GetProperty("type").GetString());
        Assert.AreEqual("string", properties.GetProperty("arguments").GetProperty("items").GetProperty("type").GetString());
        Assert.AreEqual("string", properties.GetProperty("standardInput").GetProperty("type").GetString());
    }

    [TestMethod]
    public void CallTool_ArgumentsAndStandardInput_ReachTheCommandAndItsAnswerComesBack()
    {
        JsonElement arguments = JsonElement.Parse("""{"arguments":["-e","a b"],"standardInput":"typed"}""");

        SnipToolResult? result = Call(s_echo, arguments);

        Assert.AreEqual(new SnipToolResult(7, "-e|a b", "typed", IsError: false), result);
    }

    [TestMethod]
    public void CallTool_EmptyOrMissingArgumentsObject_RunsTheCommandWithNoArguments()
    {
        SnipToolResult expected = new(7, string.Empty, string.Empty, IsError: false);

        Assert.AreEqual(expected, Call(s_echo, JsonElement.Parse("{}")));
        Assert.AreEqual(expected, Call(s_echo, default));
    }

    [TestMethod]
    public void CallTool_CancellationToken_ReachesTheCommand()
    {
        using CancellationTokenSource source = new();
        CancellationToken received = default;
        FakeCommand command = new((_, invocation) =>
        {
            received = invocation.Cancellation;
            return 0;
        });

        new SnipToolCatalogue([command]).CallTool("snip_sample", default, source.Token);

        Assert.AreEqual(source.Token, received);
    }

    // The finder would let a client run any command (ADR-0185).
    [TestMethod]
    [DataRow("--preview=echo ran")]
    [DataRow("--select-1\",\"--bind=start:reload(echo ran)")]
    public void CallTool_FzfsFinder_IsAnsweredAsWithoutATerminal(string options)
    {
        SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.All).CallTool(
            "snip_fuzzy", JsonElement.Parse($$"""{"arguments":["{{options}}"],"standardInput":"a\n"}"""), CancellationToken.None);

        string error = OperatingSystem.IsWindows() ? "The handle is invalid.\n" : "inappropriate ioctl for device\n";
        Assert.AreEqual(new SnipToolResult(2, string.Empty, error, IsError: false), result);
    }

    [TestMethod]
    public void CallTool_CommandThrowsFormatException_IsNotReportedAsRefusedArguments()
    {
        FakeCommand command = new((_, _) => throw new FormatException("a fault in the command"));

        Assert.ThrowsExactly<FormatException>(() => Call(command, default));
    }

    [TestMethod]
    [DataRow("sample")]
    [DataRow("snip_other")]
    [DataRow("SNIP_SAMPLE")]
    public void CallTool_UnknownToolName_ReturnsNull(string toolName)
    {
        Assert.IsNull(new SnipToolCatalogue([s_echo]).CallTool(toolName, default, CancellationToken.None));
    }

    [TestMethod]
    [DataRow("[]", "the tool's arguments must be a JSON object.")]
    [DataRow("""{"arguments":"-e json"}""", "'arguments' must be an array of strings.")]
    [DataRow("""{"arguments":["-d",1]}""", "'arguments' must be an array of strings.")]
    [DataRow("""{"standardInput":null}""", "'standardInput' must be a string.")]
    [DataRow("""{"args":[]}""", "unknown property 'args'; use 'arguments' and 'standardInput'.")]
    [DataRow("""{"arguments":["\ud800"]}""", "a string in the tool's arguments is not valid Unicode.")]
    [DataRow("""{"standardInput":"\ud800"}""", "a string in the tool's arguments is not valid Unicode.")]
    [DataRow("""{"\ud800":1}""", "a string in the tool's arguments is not valid Unicode.")]
    public void CallTool_ArgumentsBreakTheInputSchema_ReturnsAUsageErrorWithoutRunningTheCommand(string json, string message)
    {
        FakeCommand command = new(FailBecauseTheCommandRan);

        SnipToolResult? result = Call(command, JsonElement.Parse(json));

        Assert.AreEqual(new SnipToolResult(SnipExitCodes.UsageError, string.Empty, "snip_sample: " + message, IsError: true), result);
    }

    private static int FailBecauseTheCommandRan(ISnipCommand command, SnipInvocation invocation) =>
        throw new AssertFailedException("The command ran.");

    private static SnipToolResult? Call(ISnipCommand command, JsonElement arguments) =>
        new SnipToolCatalogue([command]).CallTool("snip_sample", arguments, CancellationToken.None);
}
