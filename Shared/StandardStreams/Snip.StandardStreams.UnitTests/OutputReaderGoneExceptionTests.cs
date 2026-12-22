namespace Snip.StandardStreams;

[TestClass]
public sealed class OutputReaderGoneExceptionTests
{
    [TestMethod]
    public void Constructors_KeepWhatTheyAreGiven()
    {
        InvalidOperationException cause = new();

        Assert.AreEqual("The program reading the output has gone.", new OutputReaderGoneException().Message);
        Assert.AreEqual("gone", new OutputReaderGoneException("gone").Message);
        Assert.AreSame(cause, new OutputReaderGoneException("gone", cause).InnerException);
    }
}
