namespace Snip.Jq.Options;

[TestClass]
public sealed class JqArgumentFileContentTests
{
    [TestMethod]
    public void FromBytes_Bytes_HasBytesAndNoFailure()
    {
        JqArgumentFileContent content = JqArgumentFileContent.FromBytes([1, 2]);

        CollectionAssert.AreEqual(new byte[] { 1, 2 }, content.Bytes);
        Assert.IsNull(content.OpenFailure);
    }

    [TestMethod]
    public void FromOpenFailure_Reason_HasTheReasonAndNoBytes()
    {
        JqArgumentFileContent content = JqArgumentFileContent.FromOpenFailure("No such file or directory");

        Assert.IsNull(content.Bytes);
        Assert.AreEqual("No such file or directory", content.OpenFailure);
    }

    [TestMethod]
    public void Factories_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqArgumentFileContent.FromBytes(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqArgumentFileContent.FromOpenFailure(null!));
    }
}
