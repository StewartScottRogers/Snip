namespace Snip.Gdu;

[TestClass]
public sealed class GduFlagAtCursorTests
{
    private static readonly GduCobraCommand Root = GduCobraCommand.For(new GduCommandTarget(GduCommandKind.Root, null, []), 4);

    [TestMethod]
    [DataRow(null, "", "x", "x")]
    [DataRow(null, "a", "x", "a", "x")]
    [DataRow(null, "--top", "-", "--top", "-")]
    [DataRow("top", "", "5", "--top", "5")]
    [DataRow("top", "a", "", "a", "-nt", "")]
    [DataRow("top", "a", "5", "a", "-nt=5")]
    [DataRow("top", "", "=5", "--top", "=5")]
    [DataRow(null, "--top=5", "x", "--top=5", "x")]
    [DataRow(null, "-n", "x", "-n", "x")]
    [DataRow(null, "--", "x", "--", "x")]
    [DataRow(null, "-", "x", "-", "x")]
    [DataRow("non-interactive", "", "x", "-n", "--=x")]
    [DataRow(null, "a", "x", "a", "--=x")]
    [DataRow("version", "", "", "--version=")]
    public void Read_CommandLine_FindsTheFlagWhoseValueIsTyped(string? flag, string arguments, string toComplete, params string[] words)
    {
        GduFlagAtCursor cursor = GduFlagAtCursor.Read(Root, words[..^1], words[^1]);

        Assert.IsNull(cursor.Error);
        Assert.AreEqual(flag, cursor.Flag?.Name);
        Assert.AreEqual(arguments, string.Join('|', cursor.Arguments));
        Assert.AreEqual(toComplete, cursor.ToComplete);
    }

    [TestMethod]
    [DataRow("foo", "", "--foo=c")]
    [DataRow("foo", "--foo", "--foo", "c")]
    [DataRow("q", "-nq", "-nq", "--=c")]
    public void Read_UnknownFlag_KeepsEveryWordAndNamesTheFlag(string flag, string arguments, params string[] words)
    {
        GduFlagAtCursor cursor = GduFlagAtCursor.Read(Root, words[..^1], words[^1]);

        Assert.IsNull(cursor.Flag);
        Assert.AreEqual($"Subcommand 'gdu' does not support flag '{flag}'", cursor.Error);
        Assert.AreEqual(arguments, string.Join('|', cursor.Arguments));
        Assert.AreEqual(words[^1], cursor.ToComplete);
    }
}
