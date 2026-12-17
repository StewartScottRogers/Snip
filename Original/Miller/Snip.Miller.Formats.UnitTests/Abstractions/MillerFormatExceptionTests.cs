namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class MillerFormatExceptionTests
{
    [TestMethod]
    public void Constructor_NoArguments_HasDefaultMessage()
    {
        MillerFormatException exception = new();

        Assert.IsNull(exception.InnerException);
    }

    [TestMethod]
    public void Constructor_MessageAndInner_KeepsBoth()
    {
        InvalidOperationException inner = new("inner");

        MillerFormatException exception = new("mlr: x", inner);

        Assert.AreEqual("mlr: x", exception.Message);
        Assert.AreSame(inner, exception.InnerException);
    }
}
