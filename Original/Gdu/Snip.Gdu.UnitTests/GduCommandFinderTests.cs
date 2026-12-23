namespace Snip.Gdu;

[TestClass]
public sealed class GduCommandFinderTests
{
    [TestMethod]
    [DataRow("Root", null, "-np|t", "-np", "t")]
    [DataRow("Root", null, "", "")]
    [DataRow("Root", null, "t|help", "t", "help")]
    [DataRow("Root", null, "-h|help", "-h", "help")]
    [DataRow("Root", null, "--top|help", "--top", "help")]
    [DataRow("Root", null, "--config-file|help", "--config-file", "help")]
    [DataRow("Root", null, "--|help", "--", "help")]
    [DataRow("Root", null, "-|-x=1|--a=b", "-", "-x=1", "--a=b")]
    [DataRow("Help", null, "-np", "-np", "help")]
    [DataRow("Help", null, "--version", "--version", "help")]
    [DataRow("Help", null, "completion", "help", "completion")]
    [DataRow("Completion", null, "", "completion")]
    [DataRow("Completion", null, "bogus", "completion", "bogus")]
    [DataRow("Completion", null, "-h|bash", "completion", "-h", "bash")]
    [DataRow("Completion", null, "--|bash", "completion", "--", "bash")]
    [DataRow("CompletionShell", "bash", "", "completion", "bash")]
    [DataRow("CompletionShell", "zsh", "--no-descriptions=1|x", "completion", "zsh", "--no-descriptions=1", "x")]
    [DataRow("DynamicCompletion", null, "a", "__complete", "a")]
    [DataRow("DynamicCompletionWithoutDescriptions", null, "", "__completeNoDesc")]
    public void Find_CommandLine_FindsTheCommandAsCobraDoes(string kind, string? shell, string rest, params string[] arguments)
    {
        GduCommandTarget target = GduCommandFinder.Find(arguments);

        Assert.AreEqual(Enum.Parse<GduCommandKind>(kind), target.Kind);
        Assert.AreEqual(shell, target.Shell);
        Assert.AreEqual(rest, string.Join('|', target.Arguments));
    }
}
