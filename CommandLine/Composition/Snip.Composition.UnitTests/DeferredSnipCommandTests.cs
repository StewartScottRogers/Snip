using Snip.Command.Abstractions;

namespace Snip.Composition;

[TestClass]
public sealed class DeferredSnipCommandTests
{
    [TestMethod]
    public void Name_DoesNotMakeTheCommand()
    {
        DeferredSnipCommand command = new("stub", () => throw new AssertFailedException("the command was made"));

        Assert.AreEqual("stub", command.Name);
    }

    [TestMethod]
    public void EveryOtherMember_IsTheCommandsOwnMadeOnce()
    {
        int made = 0;
        StubCommand stub = new();
        DeferredSnipCommand command = new("stub", () =>
        {
            made++;
            return stub;
        });

        Assert.AreEqual(stub.Summary, command.Summary);
        Assert.AreSame(stub.Upstream, command.Upstream);
        Assert.IsTrue(command.IsPorted);
        Assert.AreEqual(stub.AiHelp, command.AiHelp);
        Assert.AreEqual(7, command.Run(new SnipInvocation([], TextReader.Null, TextWriter.Null, TextWriter.Null, CancellationToken.None)));
        Assert.AreEqual(1, made);
    }

    private sealed class StubCommand : ISnipCommand
    {
        public string Name => "stub";

        public string Summary => "Does nothing";

        public UpstreamReference Upstream { get; } = new("stub", new Uri("https://example.invalid/"));

        public bool IsPorted => true;

        public string AiHelp => "Help";

        public int Run(SnipInvocation invocation) => 7;
    }
}
