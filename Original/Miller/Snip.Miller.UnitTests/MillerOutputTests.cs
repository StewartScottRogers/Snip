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
        Assert.AreSame(output, millerOutput.DirectMessages);
        Assert.AreSame(error, millerOutput.ProgramError);
        Assert.AreSame(error, millerOutput.Error);
    }

    [TestMethod]
    public void WriteErrorMessage_WithAStreamForTheProgramsText_GoesToTheMessages()
    {
        using StringWriter messages = new();
        using StringWriter programError = new();
        MillerOutput millerOutput = new(TextWriter.Null, messages) { ProgramError = programError };

        millerOutput.WriteErrorMessage("message\n");
        millerOutput.WriteStandardError("eprint\n");

        Assert.AreEqual("message\n", messages.ToString());
        Assert.AreEqual("eprint\n", programError.ToString());
    }

    [TestMethod]
    public void WriteStandardOutput_AfterTheHeldOutputHasEnded_IsDropped()
    {
        using StringWriter output = new();
        MillerOutput millerOutput = new(output, TextWriter.Null);

        millerOutput.WriteStandardOutput("before\n");
        millerOutput.EndHeld();
        millerOutput.WriteStandardOutput("after\n");
        millerOutput.WriteHeld();

        Assert.AreEqual("before\n", output.ToString());
    }
}
