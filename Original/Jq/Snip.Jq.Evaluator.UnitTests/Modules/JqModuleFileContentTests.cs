using Snip.Jq.Evaluator.Modules;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

[TestClass]
public sealed class JqModuleFileContentTests
{
    [TestMethod]
    public void FromBytes_Bytes_HasNoFailure()
    {
        JqModuleFileContent content = JqModuleFileContent.FromBytes([1]);

        CollectionAssert.AreEqual(new byte[] { 1 }, content.Bytes);
        Assert.IsNull(content.OpenFailure);
    }

    [TestMethod]
    public void FromOpenFailure_Reason_HasNoBytes()
    {
        JqModuleFileContent content = JqModuleFileContent.FromOpenFailure("It's a directory");

        Assert.IsNull(content.Bytes);
        Assert.AreEqual("It's a directory", content.OpenFailure);
    }

    [TestMethod]
    public void Factories_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqModuleFileContent.FromBytes(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqModuleFileContent.FromOpenFailure(null!));
    }
}
