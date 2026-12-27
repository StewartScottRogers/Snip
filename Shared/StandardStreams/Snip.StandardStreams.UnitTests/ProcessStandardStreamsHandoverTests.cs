namespace Snip.StandardStreams;

/// <summary>Which writers a started program can be given the process's own stream for (ADR-0506).</summary>
[TestClass]
public sealed class ProcessStandardStreamsHandoverTests
{
    private int enabled;

    [TestMethod]
    public void TryHandToProgram_ACallersOwnWriter_IsRefused()
    {
        using StringWriter writer = new();

        Assert.IsFalse(ProcessStandardStreams.TryHandToProgram(writer));
    }

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public void TryHandToProgram_ATerminalsWriter_IsAcceptedAndEscapesAreEnabledForStandardOutputAlone(bool isStandardOutput, int calls)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        bool isHanded = ProcessStandardStreams.TryHandToProgram(isStandardOutput ? output : error, output, error, () => enabled++);

        Assert.IsTrue(isHanded);
        Assert.AreEqual(calls, enabled);
    }

    [TestMethod]
    public void TryHandToProgram_ATerminalsWriter_IsFlushedFirst()
    {
        using MemoryStream stream = new();
        using StreamWriter writer = new(stream);
        writer.Write('a');

        _ = ProcessStandardStreams.TryHandToProgram(writer, writer, null, () => enabled++);

        Assert.AreEqual(1, stream.Length);
    }

    [TestMethod]
    public void TryHandToProgram_NoWriter_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => ProcessStandardStreams.TryHandToProgram(null!));
}
