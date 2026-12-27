namespace Snip.StandardStreams;

[TestClass]
public sealed class ProcessStandardStreamsTests
{
    [TestMethod]
    public void FindStreamOf_AWriterOverADescriptor_IsItsStream()
    {
        using DescriptorStream stream = new(new FakeDescriptor(), FileAccess.Write);
        using StreamWriter writer = new(stream);

        Assert.AreSame(stream, ProcessStandardStreams.FindStreamOf(writer));
    }

    // As the .NET API and the MCP server run a command.
    [TestMethod]
    public void FindStreamOf_AWriterOfTheCallersOwn_IsNull()
    {
        using StringWriter text = new();
        using StreamWriter bytes = new(new MemoryStream());

        Assert.IsNull(ProcessStandardStreams.FindStreamOf(text));
        Assert.IsNull(ProcessStandardStreams.FindStreamOf(bytes));
    }
}
