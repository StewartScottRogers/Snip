namespace Snip.Command.Abstractions;

[TestClass]
public sealed class NotYetPortedTests
{
    private sealed class SampleCommand : ISnipCommand
    {
        public string Name => "sample";

        public string Summary => "A sample command.";

        public UpstreamReference Upstream { get; } = new("upstream", new Uri("https://example.org/upstream"));

        public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
    }

    [TestMethod]
    public void Report_WritesTheCommandAndUpstreamToStandardErrorAndReturnsUsageError()
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, output, error, CancellationToken.None);

        int exitCode = new SampleCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual("snip sample: not yet ported from upstream." + Environment.NewLine, error.ToString());
        Assert.AreEqual(string.Empty, output.ToString());
    }
}
