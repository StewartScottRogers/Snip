using Snip.Command.Abstractions;

namespace Snip.Ripgrep;

[TestClass]
public sealed class RipgrepEnvironmentTests
{
    [TestMethod]
    public void ForThisMachine_TextStreams_AreNeitherTerminalNorFile()
    {
        RipgrepEnvironment environment = RipgrepEnvironment.ForThisMachine();
        using StringReader input = new("text");
        SnipInvocation invocation = new([], input, TextWriter.Null, TextWriter.Null, CancellationToken.None);

        Assert.IsFalse(environment.OutputIsTerminal(invocation));
        Assert.IsTrue(environment.InputIsReadable(invocation));
        Assert.IsNull(environment.FindOutputFile(invocation with { Output = new StringWriter() }));
        Assert.AreEqual(Environment.CurrentDirectory, environment.WorkingDirectory);
        Assert.AreEqual(OperatingSystem.IsWindows(), environment.IsWindows);
    }

    [TestMethod]
    public void FindOutputFile_StreamWriter_AsksTheProcess()
    {
        using StreamWriter output = new(new MemoryStream());

        // The answer depends on how the test host was started; only that it is asked for is pinned.
        _ = RipgrepEnvironment.ForThisMachine().FindOutputFile(new SnipInvocation([], TextReader.Null, output, TextWriter.Null, CancellationToken.None));
    }

    [TestMethod]
    public void IsTerminal_OnlyTheConsolesOwnUnredirectedOutput_IsOne()
    {
        using StringWriter console = new();
        using StringWriter other = new();

        Assert.IsTrue(RipgrepEnvironment.IsTerminal(console, console, consoleIsRedirected: false));
        Assert.IsFalse(RipgrepEnvironment.IsTerminal(console, console, consoleIsRedirected: true));
        Assert.IsFalse(RipgrepEnvironment.IsTerminal(other, console, consoleIsRedirected: false));
    }

    [TestMethod]
    public void IsReadable_StreamReader_AsksTheProcess()
    {
        using StreamReader input = new(new MemoryStream());

        Assert.IsTrue(RipgrepEnvironment.IsReadable(input, TextReader.Null, () => true));
        Assert.IsFalse(RipgrepEnvironment.IsReadable(input, TextReader.Null, () => false));
    }

    [TestMethod]
    public void IsReadable_Text_CountsWhenItIsNotEmptyAndNotTheConsole()
    {
        using StringReader text = new("a");
        using StringReader empty = new(string.Empty);

        Assert.IsTrue(RipgrepEnvironment.IsReadable(text, empty, () => false));
        Assert.IsFalse(RipgrepEnvironment.IsReadable(empty, text, () => true));
        Assert.IsFalse(RipgrepEnvironment.IsReadable(text, text, () => true));
        Assert.IsFalse(RipgrepEnvironment.IsReadable(TextReader.Null, text, () => true));
    }

    [TestMethod]
    public void IsReadable_PipedText_CountsEvenWhenItIsEmpty()
    {
        using PipedTextReader empty = new(string.Empty);
        using StringReader console = new(string.Empty);

        Assert.IsTrue(RipgrepEnvironment.IsReadable(empty, console, () => false));
    }
}
