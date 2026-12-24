namespace Snip.StandardStreams;

[TestClass]
public sealed class MsysTerminalTests
{
    private const string TerminalName = @"\msys-1888ae32e00d56aa-pty0-to-master";

    [TestMethod]
    [DataRow(TerminalName, true)]
    [DataRow(@"\msys-tools", false)]
    [DataRow(null, false, DisplayName = "no pipe")]
    public void IsWrittenToBy_WriterOverTheStandardOutput_GoesByThePipesName(string? pipeName, bool expected)
    {
        using DescriptorStream stream = new(new FakeDescriptor { PipeName = pipeName }, FileAccess.Write);
        using StreamWriter writer = new(stream);

        Assert.AreEqual(expected, MsysTerminal.IsWrittenToBy(writer));
    }

    // As the .NET API and the MCP server run a command.
    [TestMethod]
    public void IsWrittenToBy_WriterOfTheCallersOwn_IsFalse()
    {
        using StringWriter text = new();
        using StreamWriter bytes = new(new MemoryStream());

        Assert.IsFalse(MsysTerminal.IsWrittenToBy(text));
        Assert.IsFalse(MsysTerminal.IsWrittenToBy(bytes));
    }

    [TestMethod]
    public void ProcessStandardStreamsIsWrittenToBy_Writer_IsTrueOnlyForTheProcesssOwnOutput()
    {
        using DescriptorStream stream = new(new FakeDescriptor(), FileAccess.Write);
        using StreamWriter output = new(stream);
        using StreamWriter bytes = new(new MemoryStream());
        using StringWriter text = new();

        Assert.IsTrue(ProcessStandardStreams.IsWrittenToBy(output));
        Assert.IsTrue(ProcessStandardStreams.IsWrittenToBy(Console.Out));
        Assert.IsFalse(ProcessStandardStreams.IsWrittenToBy(bytes));
        Assert.IsFalse(ProcessStandardStreams.IsWrittenToBy(text));
    }
}
