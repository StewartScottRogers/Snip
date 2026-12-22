using Snip.Fzf.Options.Typed.Walker;
using Snip.Ignore;

namespace Snip.Fzf.Source.Walking;

[TestClass]
public sealed class FzfWalkerVisitorTests
{
    [TestMethod]
    public void VisitIgnoreFileError_ListsNothing()
    {
        FzfWalkerPaths paths = new(onWindows: false, usesForwardSlashes: false);
        List<string> listed = [];
        FzfWalkerVisitor visitor = new(
            FzfWalkerSettings.Default,
            paths,
            new FzfSkippedDirectories(FzfWalkerSettings.Default, paths, onWindows: false),
            new ScriptedTree().System(),
            ".",
            listed.Add);

        visitor.VisitIgnoreFileError(new IgnoreFileError(".gitignore", null, null, new IOException()));

        Assert.IsEmpty(listed);
    }
}
