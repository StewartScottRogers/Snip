using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// <c>get_search_list</c>, <c>get_prog_origin</c> and <c>get_jq_origin</c>: jq-1.8.2 gives its <c>-L</c> paths (or the
/// default list, measured as <c>["~/.jq","$ORIGIN/../lib/jq","$ORIGIN/../lib"]</c>), the program's directory and
/// the jq executable's directory, never read from <c>JQ_LIBRARY_PATH</c> or <c>JQ_ORIGIN</c> (measured).
/// </summary>
[TestClass]
public sealed class JqModuleBuiltinsTests
{
    [TestMethod]
    public void Register_Builtins_GiveTheSettings()
    {
        string output = ModuleProgramRunner.Run("get_search_list, get_prog_origin, get_jq_origin", ModuleFixture.Library());

        Assert.AreEqual("[\"/lib\"]\n\"/work\"\n\"/jq/bin\"", output);
    }

    [TestMethod]
    public void Register_DefaultSettings_GiveJqsDefaultSearchList()
    {
        string output = ModuleProgramRunner.Run("get_search_list", new JqModuleSettings(new FakeModuleFiles()));

        Assert.AreEqual("[\"~/.jq\",\"$ORIGIN/../lib/jq\",\"$ORIGIN/../lib\"]", output);
    }

    [TestMethod]
    public void Register_NullArgument_Throws()
    {
        JqModuleSettings settings = new(new FakeModuleFiles());

        Assert.ThrowsExactly<ArgumentNullException>(() => JqModuleBuiltins.Register(null!, settings, new FakeProcessHost()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqModuleBuiltins.Register(new JqBuiltinCatalogue(), null!, new FakeProcessHost()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqModuleBuiltins.Register(new JqBuiltinCatalogue(), settings, null!));
    }
}
