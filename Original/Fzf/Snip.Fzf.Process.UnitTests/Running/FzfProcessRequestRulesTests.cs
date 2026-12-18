namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class FzfProcessRequestRulesTests
{
    [TestMethod]
    public void ThrowIfInvalid_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfProcessRequestRules.ThrowIfInvalid(null!));
    }

    [TestMethod]
    [DataRow(FzfOutputMode.Stream, FzfOutputMode.Capture, "A streamed standard output needs a StandardOutputReader. (Parameter 'request')")]
    [DataRow(FzfOutputMode.MergeIntoStandardOutput, FzfOutputMode.Capture, "Only standard error can be merged into standard output. (Parameter 'request')")]
    [DataRow(FzfOutputMode.Capture, FzfOutputMode.Stream, "Only standard output can be streamed. (Parameter 'request')")]
    public void ThrowIfInvalid_ImpossibleStreams_ThrowsSayingWhy(FzfOutputMode output, FzfOutputMode error, string message)
    {
        FzfProcessRequest request = new(FzfCommandLine.Of("x")) { StandardOutput = output, StandardError = error };

        Assert.AreEqual(message, Assert.ThrowsExactly<ArgumentException>(() => FzfProcessRequestRules.ThrowIfInvalid(request)).Message);
    }

    [TestMethod]
    public void ThrowIfInvalid_StreamWithReader_Passes()
    {
        FzfProcessRequest request = new(FzfCommandLine.Of("x"))
        {
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = (_, _) => Task.CompletedTask,
            StandardError = FzfOutputMode.MergeIntoStandardOutput,
            StandardInputMode = FzfInputMode.Bytes,
            StandardInput = new byte[] { 1 },
        };

        FzfProcessRequestRules.ThrowIfInvalid(request);

        Assert.AreEqual(1, request.StandardInput.Span[0]);
    }
}
