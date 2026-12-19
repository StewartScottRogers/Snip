using Snip.Jq.Evaluator.Modules;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

[TestClass]
public sealed class JqModuleSettingsTests
{
    [TestMethod]
    public void Constructor_Defaults_AreJqsWithNoHome()
    {
        JqModuleSettings settings = new(new FakeModuleFiles());

        CollectionAssert.AreEqual(new[] { "~/.jq", "$ORIGIN/../lib/jq", "$ORIGIN/../lib" }, settings.SearchPaths.ToArray());
        Assert.AreEqual(".", settings.JqOrigin);
        Assert.AreEqual(".", settings.ProgramOrigin);
        Assert.IsNull(settings.Home);
        Assert.AreEqual("\n", settings.Newline);
    }

    [TestMethod]
    public void Constructor_NullFiles_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqModuleSettings(null!));
    }
}
