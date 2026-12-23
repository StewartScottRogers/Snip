namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class AbsolutePathExceptionTests
{
    [TestMethod]
    public void Constructors_GivenAReason_KeepIt()
    {
        IOException cause = new();

        Assert.IsNotNull(new AbsolutePathException().Message);
        Assert.AreEqual("why", new AbsolutePathException("why").Message);
        Assert.AreSame(cause, new AbsolutePathException("why", cause).InnerException);
    }
}
