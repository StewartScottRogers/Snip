using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>jq-1.8.2's <c>validate_relpath</c>, <c>find_lib</c> and <c>dirname</c>, as src/linker.c words them.</summary>
[TestClass]
public sealed class JqModuleLocatorTests
{
    [TestMethod]
    [DataRow("a/b.jq", "a")]
    [DataRow("/a.jq", "/")]
    [DataRow("a.jq", ".")]
    [DataRow("C:\\lib\\a.jq", "C:\\lib")]
    public void DirectoryOf_Path_IsItsDirectory(string path, string expected)
    {
        Assert.AreEqual(expected, JqModuleLocator.DirectoryOf(path));
    }

    [TestMethod]
    public void Find_PathWithANul_IsRefused()
    {
        JqModuleLookup found = JqModuleLocator.Find("a\0b", [new JqString("/lib")], ".jq", new JqModuleSettings(new FakeModuleFiles()), null);

        Assert.AreEqual(new JqModuleLookup(null, "Module path contains a NUL byte"), found);
    }

    [TestMethod]
    public void Find_EmptySearchDirectory_IsSkipped()
    {
        FakeModuleFiles files = new FakeModuleFiles().With("/lib/x/y/y.jq", "def f: 1;");

        JqModuleLookup found = JqModuleLocator.Find("x/y", [new JqString(string.Empty), JqValue.Null, new JqString("/lib")], ".jq", new JqModuleSettings(files), "/origin");

        Assert.AreEqual(new JqModuleLookup("/lib/x/y/y.jq", null), found);
    }
}
