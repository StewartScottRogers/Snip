namespace Snip.Gdu;

[TestClass]
public sealed class GduHelpTextsTests
{
    [TestMethod]
    public void Root_ProcessorCount_IsNamedAsTheCapOfMaxCores()
    {
        string help = GduHelpTexts.Root(12);

        StringAssert.Contains(help, "at most 12; 0 leaves it to Go");
        Assert.DoesNotContain("\r", help);
        StringAssert.EndsWith(help, "Use \"gdu [command] --help\" for more information about a command.\n");
    }

    [TestMethod]
    public void Script_EachShell_EndsInALineFeedAndAsksForCompletionsOnce()
    {
        foreach (string shell in GduHelpTexts.Shells)
        {
            string script = GduHelpTexts.Script(shell, withDescriptions: true);

            Assert.AreEqual(1, script.Split(" __complete ").Length - 1, shell);
            Assert.DoesNotContain("__completeNoDesc", script, shell);
            StringAssert.Contains(GduHelpTexts.Script(shell, withDescriptions: false), " __completeNoDesc ", shell);
            StringAssert.StartsWith(GduHelpTexts.Shell(shell), "Generate the autocompletion script for ", shell);
        }
    }
}
