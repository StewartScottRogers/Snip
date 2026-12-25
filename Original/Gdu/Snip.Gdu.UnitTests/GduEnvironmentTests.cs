using Snip.Command.Abstractions;

namespace Snip.Gdu;

[TestClass]
public sealed class GduEnvironmentTests
{
    [TestMethod]
    public void IsTerminal_TheConsolesOwnOutputNotRedirected_IsTrue()
    {
        using StringWriter console = new();

        Assert.IsTrue(GduEnvironment.IsTerminal(console, console, consoleIsRedirected: false));
        Assert.IsFalse(GduEnvironment.IsTerminal(console, console, consoleIsRedirected: true));
        Assert.IsFalse(GduEnvironment.IsTerminal(TextWriter.Null, console, consoleIsRedirected: false));
    }

    [TestMethod]
    public void ErrorIsTerminal_NotTheConsolesOwnError_IsFalse()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        Assert.IsFalse(GduEnvironment.ForThisMachine().ErrorIsTerminal(invocation));
    }

    [TestMethod]
    public void ForThisMachine_ReadsTheRealMachine()
    {
        GduEnvironment environment = GduEnvironment.ForThisMachine();

        Assert.AreEqual(Environment.ProcessorCount, environment.ProcessorCount);
        Assert.AreSame(TimeProvider.System, environment.Clock);
        Assert.AreEqual(OperatingSystem.IsWindows(), environment.ScanFiles.IsWindows);
        Assert.AreEqual(Environment.GetEnvironmentVariable("PATH"), environment.ReadVariable("PATH"));
    }
}
