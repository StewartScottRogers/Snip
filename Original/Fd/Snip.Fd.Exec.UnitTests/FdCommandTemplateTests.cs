namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdCommandTemplateTests
{
    private static readonly FdPlaceholderExpander Expander = new(FdPathSyntax.Unix, null);

    [TestMethod]
    public void ForEachResult_NoPlaceholder_AppendsThePath()
    {
        FdCommandTemplate template = FdCommandTemplate.ForEachResult(["echo", "hi"]);

        IReadOnlyList<string> commandLine = template.ExpandFor("./a.md", Expander);

        CollectionAssert.AreEqual(new[] { "echo", "hi", "./a.md" }, commandLine.ToArray());
    }

    [TestMethod]
    public void ForEachResult_Placeholder_AppendsNothing()
    {
        FdCommandTemplate template = FdCommandTemplate.ForEachResult(["echo", "[{/}]"]);

        IReadOnlyList<string> commandLine = template.ExpandFor("./a.md", Expander);

        CollectionAssert.AreEqual(new[] { "echo", "[a.md]" }, commandLine.ToArray());
    }

    [TestMethod]
    public void ForBatch_NoPlaceholder_AppendsEveryPath()
    {
        FdCommandTemplate template = FdCommandTemplate.ForBatch(["echo", "B"]);

        IReadOnlyList<string> commandLine = template.ExpandForBatch(["./x", "./y"], Expander);

        CollectionAssert.AreEqual(new[] { "echo", "B", "./x", "./y" }, commandLine.ToArray());
    }

    [TestMethod]
    public void ForBatch_InlinePlaceholder_RepeatsTheArgumentPerPathInPlace()
    {
        FdCommandTemplate template = FdCommandTemplate.ForBatch(["echo", "a{/.}b", "C"]);

        IReadOnlyList<string> commandLine = template.ExpandForBatch(["./noext", "./a.tar.gz"], Expander);

        CollectionAssert.AreEqual(new[] { "echo", "anoextb", "aa.tarb", "C" }, commandLine.ToArray());
    }

    [TestMethod]
    [DataRow(new[] { "echo", "{}", "{/}" }, FdCommandTemplate.OnePlaceholderOnlyMessage)]
    [DataRow(new[] { "echo", "{/}{.}" }, FdCommandTemplate.OnePlaceholderOnlyMessage)]
    [DataRow(new[] { "{}" }, FdCommandTemplate.FixedExecutableMessage)]
    public void ForBatch_RefusedCommand_ThrowsFdsMessage(string[] commandLine, string expected)
    {
        FdExecTemplateException exception = Assert.ThrowsExactly<FdExecTemplateException>(() => FdCommandTemplate.ForBatch(commandLine));

        Assert.AreEqual(expected, exception.Message);
    }

    [TestMethod]
    public void ForEachResult_EmptyCommandLine_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => FdCommandTemplate.ForEachResult([]));
    }

    [TestMethod]
    public void ForEachResult_NullCommandLine_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdCommandTemplate.ForEachResult(null!));
    }

    [TestMethod]
    public void ExpandForBatch_NullPaths_Throws()
    {
        FdCommandTemplate template = FdCommandTemplate.ForBatch(["echo"]);

        Assert.ThrowsExactly<ArgumentNullException>(() => template.ExpandForBatch(null!, Expander));
    }
}
