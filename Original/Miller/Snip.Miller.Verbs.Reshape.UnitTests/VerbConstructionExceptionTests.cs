namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class VerbConstructionExceptionTests
{
    [TestMethod]
    public void Constructor_NoArguments_HasDefaultMessage()
    {
        VerbConstructionException exception = new();

        Assert.IsFalse(string.IsNullOrEmpty(exception.Message));
    }

    [TestMethod]
    public void Constructor_Message_KeepsIt()
    {
        VerbConstructionException exception = new("mlr nest: x");

        Assert.AreEqual("mlr nest: x", exception.Message);
    }

    [TestMethod]
    public void Constructor_MessageAndInner_KeepsBoth()
    {
        InvalidOperationException inner = new("inner");

        VerbConstructionException exception = new("mlr nest: x", inner);

        Assert.AreSame(inner, exception.InnerException);
    }
}
