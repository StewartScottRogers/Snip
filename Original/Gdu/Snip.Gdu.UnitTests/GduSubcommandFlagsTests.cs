namespace Snip.Gdu;

[TestClass]
public sealed class GduSubcommandFlagsTests
{
    [TestMethod]
    public void Parse_FlagsAndWords_SeparatesThemAsPflagDoes()
    {
        GduSubcommandFlags flags = GduSubcommandFlags.Parse(["a", "--no-descriptions", "-h", "-", "--help=0", "--", "-h"], takesNoDescriptions: true);

        Assert.IsNull(flags.Error);
        Assert.IsFalse(flags.Help);
        Assert.IsTrue(flags.NoDescriptions);
        CollectionAssert.AreEqual(new[] { "a", "-", "-h" }, flags.Arguments.ToArray());
        Assert.IsTrue(flags.EndedByTerminator);
        CollectionAssert.AreEquivalent(new[] { "help", "no-descriptions" }, flags.SetFlags.ToArray());
    }

    [TestMethod]
    public void Parse_BadValue_KeepsTheEarlierValueAndStops()
    {
        GduSubcommandFlags flags = GduSubcommandFlags.Parse(["-h", "--help=maybe", "--no-descriptions=no"], takesNoDescriptions: true);

        Assert.IsTrue(flags.Help);
        Assert.IsFalse(flags.NoDescriptions);
        StringAssert.Contains(flags.Error, "\"maybe\"");
    }

    [TestMethod]
    public void Parse_BadNoDescriptionsValue_KeepsTheEarlierValue()
    {
        GduSubcommandFlags flags = GduSubcommandFlags.Parse(["--no-descriptions", "--no-descriptions=no"], takesNoDescriptions: true);

        Assert.IsTrue(flags.NoDescriptions);
        StringAssert.Contains(flags.Error, "--no-descriptions");
    }
}
