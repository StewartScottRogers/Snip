namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslNodeTests
{
    [TestMethod]
    public void Constructor_Values_KeepsThem()
    {
        DslNode child = new("LocalVariable", "non_sigil_name", "x", []);

        DslNode node = new("BareBoolean", "non_sigil_name", "x", [child]);

        Assert.AreEqual("BareBoolean", node.NodeType);
        Assert.AreEqual("non_sigil_name", node.TokenType);
        Assert.AreEqual("x", node.TokenText);
        Assert.AreSame(child, node.Children[0]);
        Assert.AreEqual((1, 1), (node.Line, node.Column));
    }

    [TestMethod]
    public void Constructor_Position_KeepsIt()
    {
        DslNode node = new("LocalVariable", "non_sigil_name", "x", [], 3, 7);

        Assert.AreEqual((3, 7), (node.Line, node.Column));
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new DslNode(null!, "t", "x", []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DslNode("n", null!, "x", []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DslNode("n", "t", null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DslNode("n", "t", "x", null!));
    }
}
