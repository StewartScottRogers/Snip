namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

[TestClass]
public sealed class MillerArrayComparisonExceptionTests
{
    [TestMethod]
    public void Constructors_KeepMessageAndInnerException()
    {
        InvalidOperationException inner = new("inner");

        Assert.IsNotNull(new MillerArrayComparisonException().Message);
        Assert.AreEqual("m", new MillerArrayComparisonException("m").Message);
        Assert.AreSame(inner, new MillerArrayComparisonException("m", inner).InnerException);
    }
}
