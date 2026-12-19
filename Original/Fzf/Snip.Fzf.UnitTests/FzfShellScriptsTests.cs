using Snip.Fzf.Options;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfShellScriptsTests
{
    [TestMethod]
    public void For_EachShell_ReturnsThatShellsScript()
    {
        Assert.AreSame(FzfShellScripts.Bash, FzfShellScripts.For(FzfShellIntegration.Bash));
        Assert.AreSame(FzfShellScripts.Zsh, FzfShellScripts.For(FzfShellIntegration.Zsh));
        Assert.AreSame(FzfShellScripts.Fish, FzfShellScripts.For(FzfShellIntegration.Fish));
        Assert.AreSame(FzfShellScripts.Nushell, FzfShellScripts.For(FzfShellIntegration.Nushell));
    }

    [TestMethod]
    public void For_None_Throws() =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => FzfShellScripts.For(FzfShellIntegration.None));

    [TestMethod]
    public void Scripts_HaveNoCarriageReturns()
    {
        string all = FzfShellScripts.Bash + FzfShellScripts.Zsh + FzfShellScripts.Fish + FzfShellScripts.Nushell;

        Assert.IsFalse(all.Contains('\r', StringComparison.Ordinal));
    }
}
