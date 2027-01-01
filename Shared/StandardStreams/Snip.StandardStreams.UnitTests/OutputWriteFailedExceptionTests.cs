namespace Snip.StandardStreams;

[TestClass]
public sealed class OutputWriteFailedExceptionTests
{
    [TestMethod]
    public void Constructors_KeepWhatTheyAreGiven()
    {
        IOException cause = new("cause");

        Assert.AreEqual("The output could not be written.", new OutputWriteFailedException().Message);
        Assert.AreEqual("full", new OutputWriteFailedException("full").Message);
        Assert.AreSame(cause, new OutputWriteFailedException("full", cause).InnerException);
        Assert.AreEqual(28, new OutputWriteFailedException("full", 28).HResult);
        Assert.AreEqual("full", new OutputWriteFailedException("full", 28).Message);
    }
}
