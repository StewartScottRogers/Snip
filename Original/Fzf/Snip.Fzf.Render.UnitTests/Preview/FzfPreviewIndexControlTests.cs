namespace Snip.Fzf.Render.Preview;

/// <summary>The cases of fzf 0.76.0's own <c>TestSplitOnIND</c>, and the one measured in its preview on 2026-12-21.</summary>
[TestClass]
public sealed class FzfPreviewIndexControlTests
{
    [TestMethod]
    [DataRow("foo\n", new[] { "foo\n" })]
    [DataRow("AAA\u001b[3D\u001bDBBB\u001b[3D\u001bDCCC\n", new[] { "AAA\u001b[3D\n", "BBB\u001b[3D\n", "CCC\n" })]
    [DataRow("  AAA\u001b[3D\u001bDBBB\u001b[3D\u001bDCCC\n", new[] { "  AAA\u001b[3D\n", "  BBB\u001b[3D\n", "  CCC\n" })]
    [DataRow("\tAAA\u001b[3D\u001bDBBB\n", new[] { "\tAAA\u001b[3D\n", "        BBB\n" })]
    [DataRow("AB\u001bDCD\n", new[] { "AB\n", "  CD\n" })]
    [DataRow("AB\u001b[D\u001bDCD\n", new[] { "AB\u001b[D\n", " CD\n" })]
    [DataRow("AB\u001b[99999999999D\u001bDCD", new[] { "AB\u001b[99999999999D\n", "CD" })]
    [DataRow("ab\u001bDcd\u001b[1D\u001bDef\n", new[] { "ab\n", "  cd\u001b[1D\n", "   ef\n" })]
    public void Split_Line_KeepsTheColumnOnTheNextRow(string line, string[] expected) =>
        CollectionAssert.AreEqual(expected, FzfPreviewIndexControl.Split(line, 8).ToArray());

    [TestMethod]
    public void Split_NoLine_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => FzfPreviewIndexControl.Split(null!, 8));
}
