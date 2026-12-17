namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

[TestClass]
public sealed class MillerRegexParseExceptionTests
{
    [TestMethod]
    public void Constructors_KeepMessageAndInnerException()
    {
        InvalidOperationException inner = new("inner");

        Assert.IsNotNull(new MillerRegexParseException().Message);
        Assert.AreEqual("m", new MillerRegexParseException("m").Message);
        Assert.AreSame(inner, new MillerRegexParseException("m", inner).InnerException);
    }
}
