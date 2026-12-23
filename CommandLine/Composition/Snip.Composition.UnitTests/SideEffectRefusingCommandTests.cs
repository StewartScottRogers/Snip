using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Composition;

[TestClass]
public sealed class SideEffectRefusingCommandTests
{
    [TestMethod]
    public void Members_AreTheCommandsWithTheLimitInTheSummary()
    {
        ScriptedCommand inner = new(_ => 0);

        ISnipCommand limited = new SideEffectRefusingCommand(inner, "It only reads");

        Assert.AreEqual("scripted", limited.Name);
        Assert.AreEqual("Does as told. It only reads", limited.Summary);
        Assert.AreSame(inner.Upstream, limited.Upstream);
        Assert.IsTrue(limited.IsPorted);
        Assert.AreEqual("help", limited.AiHelp);
    }

    [TestMethod]
    public void Run_NothingRefused_ReturnsTheCommandsExitCodeAndNoMessage()
    {
        (int exitCode, string error) = Run(_ => 7);

        Assert.AreEqual(7, exitCode);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_RefusalSwallowedByTheCommand_IsStillReported()
    {
        (int exitCode, string error) = Run(_ =>
        {
            Assert.IsNotNull(SideEffectGate.FindProgramRefusal("sort"));
            return 0;
        });

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("snip scripted: running 'sort' is not allowed here; the snip command line allows it\n", error);
    }

    [TestMethod]
    public void Run_RefusalThrown_IsReportedAndDoesNotEscape()
    {
        (int exitCode, string error) = Run(_ =>
        {
            SideEffectGate.ThrowIfFileWriteRefused("a.txt");
            return 0;
        });

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("snip scripted: writing the file 'a.txt' is not allowed here; the snip command line allows it\n", error);
    }

    [TestMethod]
    public void Run_OtherFailure_Escapes()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Run(_ => throw new InvalidOperationException()));
        Assert.IsFalse(SideEffectGate.IsRefusing);
    }

    private static (int ExitCode, string Error) Run(Func<SnipInvocation, int> run)
    {
        using StringWriter error = new();
        int exitCode = new SideEffectRefusingCommand(new ScriptedCommand(run), "It only reads")
            .Run(new SnipInvocation([], TextReader.Null, TextWriter.Null, error, CancellationToken.None));
        return (exitCode, error.ToString());
    }

    private sealed class ScriptedCommand(Func<SnipInvocation, int> run) : ISnipCommand
    {
        public string Name => "scripted";

        public string Summary => "Does as told";

        public UpstreamReference Upstream { get; } = new("upstream", new Uri("https://example.com/"));

        public bool IsPorted => true;

        public string AiHelp => "help";

        public int Run(SnipInvocation invocation) => run(invocation);
    }
}
