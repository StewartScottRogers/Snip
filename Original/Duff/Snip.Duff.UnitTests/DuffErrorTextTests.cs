namespace Snip.Duff;

[TestClass]
public sealed class DuffErrorTextTests
{
    [TestMethod]
    public void Describe_MapsNotFoundAndAccessToStrerrorText()
    {
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new FileNotFoundException()));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new DirectoryNotFoundException()));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new IOException("x", unchecked((int)0x80070002))));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new IOException("x", unchecked((int)0x80070003))));
        Assert.AreEqual("Permission denied", DuffErrorText.Describe(new UnauthorizedAccessException()));
    }

    [TestMethod]
    public void Describe_OtherErrors_KeepTheirMessage()
    {
        Assert.AreEqual("Input/output error", DuffErrorText.Describe(new IOException("Input/output error", 5)));
    }
}
