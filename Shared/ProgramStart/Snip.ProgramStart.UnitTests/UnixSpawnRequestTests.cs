namespace Snip.ProgramStart;

[TestClass]
public sealed class UnixSpawnRequestTests
{
    [TestMethod]
    [DataRow("/b/tool", "/b/tool")]
    [DataRow("sub/tool", "sub/tool")]
    [DataRow("tool", "./tool")]
    public void ThroughShellInItsDirectory_ChangesThereAndNeverSearchesForTheName(string path, string run)
    {
        UnixSpawnRequest request = new(path, ["name", "a b"], ["A=1"]) { WorkingDirectory = "/base", RedirectsOutput = true };

        UnixSpawnRequest through = request.ThroughShellInItsDirectory();

        Assert.AreEqual("/bin/sh", through.Path);
        CollectionAssert.AreEqual(new[] { "sh", "-c", "cd -- \"$1\" || exit 126; shift; exec \"$@\"", "sh", "/base", run, "a b" }, through.Arguments.ToArray());
        Assert.IsNull(through.WorkingDirectory);
        Assert.IsTrue(through.RedirectsOutput);
    }

    [TestMethod]
    public void ThroughShellInItsDirectory_WithoutADirectory_StaysInTheCurrentOne() =>
        Assert.AreEqual(".", new UnixSpawnRequest("/b/tool", ["tool"], []).ThroughShellInItsDirectory().Arguments[4]);

    [TestMethod]
    public void VariablesOfThisProcess_WithNothingSet_GivesItsOwn() =>
        Assert.IsNotEmpty(UnixSpawnRequest.VariablesOfThisProcess());

    [TestMethod]
    public void VariablesOfThisProcess_SetsTheOnesGivenOverItsOwn()
    {
        IReadOnlyList<string> variables = UnixSpawnRequest.VariablesOfThisProcess([new("PATH", "/only"), new("SNIP_ADDED", "1")]);

        Assert.AreEqual("PATH=/only", variables.Single(variable => variable.StartsWith("PATH=", StringComparison.OrdinalIgnoreCase)));
        CollectionAssert.Contains(variables.ToArray(), "SNIP_ADDED=1");
    }
}
