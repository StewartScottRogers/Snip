namespace Snip.Command.Abstractions;

[TestClass]
public sealed class ISnipCommandTests
{
    private sealed class CommandDeclaringNeither : ISnipCommand
    {
        public string Name => "sample";

        public string Summary => "A sample command.";

        public UpstreamReference Upstream { get; } = new("upstream", new Uri("https://example.org/upstream"));

        public int Run(SnipInvocation invocation) => SnipExitCodes.Success;
    }

    private sealed class CommandDeclaringBoth : ISnipCommand
    {
        public string Name => "sample";

        public string Summary => "A sample command.";

        public UpstreamReference Upstream { get; } = new("upstream", new Uri("https://example.org/upstream"));

        public bool IsPorted => true;

        public string AiHelp => "Exit code 0 on success.";

        public int Run(SnipInvocation invocation) => SnipExitCodes.Success;
    }

    [TestMethod]
    public void IsPortedAndAiHelp_CommandDeclaresNeither_AreFalseAndEmpty()
    {
        ISnipCommand command = new CommandDeclaringNeither();

        bool isPorted = command.IsPorted;
        string aiHelp = command.AiHelp;

        Assert.IsFalse(isPorted);
        Assert.AreEqual(string.Empty, aiHelp);
    }

    [TestMethod]
    public void IsPortedAndAiHelp_CommandDeclaresBoth_AreTheCommandsOwnValues()
    {
        ISnipCommand command = new CommandDeclaringBoth();

        bool isPorted = command.IsPorted;
        string aiHelp = command.AiHelp;

        Assert.IsTrue(isPorted);
        Assert.AreEqual("Exit code 0 on success.", aiHelp);
    }
}
