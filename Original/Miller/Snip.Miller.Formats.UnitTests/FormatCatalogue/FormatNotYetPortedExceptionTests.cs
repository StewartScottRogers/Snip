namespace Snip.Miller.Formats.FormatCatalogue;

[TestClass]
public sealed class FormatNotYetPortedExceptionTests
{
    [TestMethod]
    public void Constructor_NoArguments_HasNoInnerException()
    {
        FormatNotYetPortedException exception = new();

        Assert.IsNull(exception.InnerException);
    }

    [TestMethod]
    public void Constructor_MessageAndInner_KeepsBoth()
    {
        InvalidOperationException inner = new("inner");

        FormatNotYetPortedException exception = new("yaml", inner);

        Assert.AreEqual("yaml", exception.Message);
        Assert.AreSame(inner, exception.InnerException);
    }
}
