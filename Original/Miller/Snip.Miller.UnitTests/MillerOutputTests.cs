namespace Snip.Miller;

[TestClass]
public sealed class MillerOutputTests
{
    [TestMethod]
    public void Write_HeldAheadAndError_GoWhereMillerPutsThem()
    {
        using StringWriter output = new();
        using StringWriter error = new();
        MillerOutput millerOutput = new(output, error);

        millerOutput.WriteStandardOutput("held\n");
        millerOutput.WriteStandardOutputAheadOfRecords("ahead\n");
        millerOutput.WriteStandardError("error\n");
        string beforeFlush = output.ToString();
        millerOutput.WriteHeld();
        millerOutput.WriteStandardOutput("dropped\n");
        millerOutput.DropHeld();
        millerOutput.WriteHeld();

        Assert.AreEqual("ahead\n", beforeFlush);
        Assert.AreEqual("ahead\nheld\n", output.ToString());
        Assert.AreEqual("error\n", error.ToString());
        Assert.AreSame(output, millerOutput.Direct);
        Assert.AreSame(error, millerOutput.Error);
    }

    [TestMethod]
    public void WriteStandardOutput_HeldTextReachesTheLimit_IsWrittenBeforeTheBatchEnds()
    {
        using StringWriter output = new();
        using StringWriter error = new();
        MillerOutput millerOutput = new(output, error);

        millerOutput.WriteStandardOutput(new string('x', MillerOutput.LargestHeldLength - 1));
        int lengthBelowTheLimit = output.GetStringBuilder().Length;
        millerOutput.WriteStandardOutput("y");

        Assert.AreEqual(0, lengthBelowTheLimit);
        Assert.AreEqual(MillerOutput.LargestHeldLength, output.GetStringBuilder().Length);
        Assert.AreEqual(0, millerOutput.Held.GetStringBuilder().Length);
    }
}
