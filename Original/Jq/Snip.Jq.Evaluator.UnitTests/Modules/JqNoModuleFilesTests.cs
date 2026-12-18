using Snip.Jq.Evaluator.Modules;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

[TestClass]
public sealed class JqNoModuleFilesTests
{
    [TestMethod]
    public void Members_AnyPath_FindAndReadNothing()
    {
        JqNoModuleFiles files = new();

        Assert.IsFalse(files.Exists("/a.jq"));
        Assert.AreEqual("/a.jq", files.ResolvePath("/a.jq"));
        Assert.AreEqual("No such file or directory", files.Read("/a.jq").OpenFailure);
    }
}
