namespace Snip.Miller.Yaml;

[TestClass]
public sealed class YamlExceptionTests
{
    [TestMethod]
    public void Constructors_KeepMessageAndCause()
    {
        InvalidOperationException cause = new("why");

        Assert.IsNotNull(new YamlException().Message);
        Assert.AreEqual("yaml: x", new YamlException("yaml: x").Message);
        Assert.AreSame(cause, new YamlException("yaml: x", cause).InnerException);
    }
}
