namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdExecTemplateExceptionTests
{
    [TestMethod]
    public void Constructors_EachForm_KeepMessageAndInnerException()
    {
        InvalidOperationException inner = new("inner");

        FdExecTemplateException[] exceptions = [new(), new("text"), new("text", inner)];

        Assert.IsNotNull(exceptions[0].Message);
        Assert.AreEqual("text", exceptions[1].Message);
        Assert.AreSame(inner, exceptions[2].InnerException);
    }
}
