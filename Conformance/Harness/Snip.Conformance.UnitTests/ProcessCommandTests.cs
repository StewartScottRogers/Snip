using System.Diagnostics;

namespace Snip.Conformance;

[TestClass]
public sealed class ProcessCommandTests
{
    [TestMethod]
    public void ToStartInfo_Command_PassesItUnchangedAndRedirectsEveryStream()
    {
        ProcessStartInfo startInfo = new ProcessCommand("fd", ["a b", "\"c\""], "work").ToStartInfo();

        Assert.AreEqual("fd", startInfo.FileName);
        CollectionAssert.AreEqual(new[] { "a b", "\"c\"" }, startInfo.ArgumentList);
        Assert.AreEqual("work", startInfo.WorkingDirectory);
        Assert.IsFalse(startInfo.UseShellExecute);
        Assert.IsTrue(startInfo.RedirectStandardInput && startInfo.RedirectStandardOutput && startInfo.RedirectStandardError);
    }

    [TestMethod]
    public void ToStartInfo_Environment_SetsValuesRemovesNullsAndInheritsTheRest()
    {
        ProcessCommand command = new("fd", [], "work")
        {
            Environment = new Dictionary<string, string?> { ["SNIP_TEST_SET"] = "1", ["PATH"] = null },
        };
        int inheritedCount = new ProcessStartInfo().Environment.Count;

        ProcessStartInfo startInfo = command.ToStartInfo();

        Assert.AreEqual("1", startInfo.Environment["SNIP_TEST_SET"]);
        Assert.IsFalse(startInfo.Environment.ContainsKey("PATH"));
        Assert.HasCount(inheritedCount, startInfo.Environment);
    }
}
