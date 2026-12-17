namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class DirectoryReadExceptionTests
{
    [TestMethod]
    public void Constructors_GivenAReason_KeepIt()
    {
        IOException cause = new();

        Assert.IsNotNull(new DirectoryReadException().Message);
        Assert.AreEqual("why", new DirectoryReadException("why").Message);
        Assert.AreSame(cause, new DirectoryReadException("why", cause).InnerException);
    }
}
