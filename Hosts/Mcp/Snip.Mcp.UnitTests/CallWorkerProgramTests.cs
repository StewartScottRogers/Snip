using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

[TestClass]
public sealed class CallWorkerProgramTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(20)]
    public void Run_ServerEndsBeforeItSentAWholeCall_RunsNothingAndSucceeds(int length)
    {
        byte[] request = CreateRequest("{}");
        using MemoryStream output = new();

        int exitCode = CallWorkerProgram.Run(new SnipToolCatalogue([]), new MemoryStream(request[..length]), output, (_, _) => Assert.Fail("The call was taken for whole."));

        Assert.AreEqual(0, exitCode);
        Assert.IsEmpty(output.ToArray());
    }

    [TestMethod]
    public void Run_CommandThrows_AnswersWithAnErrorThatSaysWhat()
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Output.Write("half an answer");
            throw new IOException("a fault in the command");
        });

        (bool isError, string json) = Run(command, "{}");

        Assert.IsTrue(isError);
        Assert.AreEqual("""{"exitCode":2,"standardOutput":"","standardError":"snip_sample: the command failed with IOException: a fault in the command"}""", json);
    }

    [TestMethod]
    [DataRow("""{"standardInput":"é\n\u00e9 😀"}""", false, "é\né 😀", DisplayName = "text beyond ASCII")]
    [DataRow("""{"standardInput":"\ud800"}""", true, "", DisplayName = "half a surrogate pair")]
    public void Run_StandardInput_ArrivesAsTheClientSentIt(string arguments, bool expectedIsError, string expectedOutput)
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Output.Write(invocation.Input.ReadToEnd());
            return 0;
        });

        (bool isError, string json) = Run(command, arguments);

        Assert.AreEqual(expectedIsError, isError);
        Assert.AreEqual(expectedOutput, JsonElement.Parse(json).GetProperty("standardOutput").GetString());
    }

    private static (bool IsError, string Json) Run(FakeCommand command, string arguments)
    {
        using MemoryStream output = new();
        int exitCode = CallWorkerProgram.Run(new SnipToolCatalogue([command]), new MemoryStream(CreateRequest(arguments)), output, (_, _) => { });
        output.Position = 0;
        CallWorkerAnswer answer = CallWorkerMessages.ReadAnswer(output);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(output.Length, output.Position);
        return (answer.IsError, Encoding.UTF8.GetString(answer.Json));
    }

    private static byte[] CreateRequest(string arguments)
    {
        using MemoryStream request = new();
        CallWorkerMessages.WriteRequest(request, new CallWorkerRequest(1, 2, "snip_sample", JsonElement.Parse(arguments)));
        return request.ToArray();
    }
}
