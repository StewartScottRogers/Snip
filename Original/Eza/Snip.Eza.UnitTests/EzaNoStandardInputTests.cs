using Snip.Command.Abstractions;

namespace Snip.Eza;

/// <summary>What <c>snip list</c> lists without a FILE when a host's caller gave no standard input, and when it gave a text (ADR-0583).</summary>
[TestClass]
public sealed class EzaNoStandardInputTests
{
    // The working folder is the process's, which a test does not change: -d names it, as `snip list -d` at a terminal does.
    [TestMethod]
    public void Run_NoFileAndNoStandardInput_ListsTheWorkingFolder()
    {
        using EzaFixture fixture = new();
        using NoStandardInputReader input = new();

        Assert.AreEqual((0, ".\n", string.Empty), fixture.RunReading(input, "-1d", "--color=never"));
    }

    [TestMethod]
    public void Run_NoFileWithStdinAndNoStandardInput_ListsNothing()
    {
        using EzaFixture fixture = new();
        using NoStandardInputReader input = new();

        Assert.AreEqual((0, string.Empty, string.Empty), fixture.RunReading(input, "-1d", "--stdin"));
    }

    [TestMethod]
    public void Run_NoFileWithAnEmptyPipedText_ListsNothing()
    {
        using EzaFixture fixture = new();
        using PipedTextReader input = new(string.Empty);

        Assert.AreEqual((0, string.Empty, string.Empty), fixture.RunReading(input, "-1d"));
    }

    [TestMethod]
    public void Run_NoFileWithAPipedText_ListsTheNamesInIt()
    {
        using EzaFixture fixture = new();
        using PipedTextReader input = new(fixture.PathOf("src") + "\n");

        Assert.AreEqual((0, "main.rs\nsub\n", string.Empty), fixture.RunReading(input, "-1"));
    }
}
