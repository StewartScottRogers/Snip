namespace Snip.RustRegex.Structure;

[TestClass]
public sealed class RustNodeTests
{
    [TestMethod]
    [DataRow("", true, true)]
    [DataRow("a", false, false)]
    [DataRow("[ab]", false, false)]
    [DataRow("\\b", true, true)]
    [DataRow("(a)", false, false)]
    [DataRow("(\\b)", true, true)]
    [DataRow("a*", false, true)]
    [DataRow("a+", false, false)]
    [DataRow("(?:a?)+", false, true)]
    [DataRow("\\b^", true, true)]
    [DataRow("^a", false, false)]
    [DataRow("a?[bc]?", false, true)]
    [DataRow("a|[bc]*", false, true)]
    [DataRow("ab|[bc]d", false, false)]
    [DataRow("^|$", true, true)]
    public void IsZeroWidthAndMayBeEmpty_Pattern_TellWhetherItMatchesTheEmptyText(string pattern, bool isZeroWidth, bool mayBeEmpty)
    {
        RustNode root = RustPattern.Read(pattern, new RustSyntaxFlags { IsUnicode = true }).Root;

        Assert.AreEqual(isZeroWidth, root.IsZeroWidth);
        Assert.AreEqual(mayBeEmpty, root.MayBeEmpty);
    }

    // What the regex crate makes of each was measured with rg 16.0.0: by which patterns that name a line feed or a NUL it refuses, and by their size.
    [TestMethod]
    [DataRow("a|b", "[61-62]")]
    [DataRow("(?:a)|(?:b)", "[61-62]")]
    [DataRow("a|[bc]", "<'a'|[62-63]>")]
    [DataRow("[ab]|[cd]", "[61-64]")]
    [DataRow("[a]|b", "[61-62]")]
    [DataRow("a|a", "'a'")]
    [DataRow("a|b|cd", "<'a'|'b'|'cd'>")]
    [DataRow("a|(?:bc|d)|e", "<'a'|'bc'|'d'|'e'>")]
    [DataRow("(a)|b", "<('a')|'b'>")]
    [DataRow("ab(?:cd)e", "'abcde'")]
    [DataRow("a(?:b[cd])e", "<'ab' [63-64] 'e'>")]
    [DataRow("\\da|\\db", "<[30-39] [61-62]>")]
    [DataRow("\\da|\\d", "<<[30-39] 'a'>|[30-39]>")]
    [DataRow("\\dab|\\dcd|\\de", "<[30-39] <'ab'|'cd'|'e'>>")]
    [DataRow("\\d(a)x|\\d(a)y", "<[30-39] <<('a') 'x'>|<('a') 'y'>>>")]
    [DataRow("a\\d|b\\d", "<<'a' [30-39]>|<'b' [30-39]>>")]
    [DataRow("|a", "<nothing|'a'>")]
    [DataRow("a{1}", "'a'")]
    [DataRow("a{0}", "nothing")]
    [DataRow("a{0,0}b", "'b'")]
    [DataRow("a{2}", "'a'{2,2}")]
    [DataRow("a{2,}", "'a'{2,}")]
    [DataRow("\\b{5}", "\\b")]
    [DataRow("\\b*", "\\b{0,1}")]
    [DataRow("(?:){4000000000}", "nothing")]
    public void Read_Pattern_SimplifiesAsTheRegexCrate(string pattern, string expected) =>
        Assert.AreEqual(expected, NodeText.Of(RustPattern.Read(pattern.Replace("\\d", "[0-9]", StringComparison.Ordinal), new RustSyntaxFlags { IsUnicode = true }).Root));

    [TestMethod]
    public void OneOf_HalfASurrogatePair_StaysAClass() => Assert.AreEqual("[D800]", NodeText.Of(RustNode.OneOf(CharacterSet.Of((0xD800, 0xD800)), isBytes: false)));

    [TestMethod]
    public void OneOf_Bytes_KeepsThatTheyAre() => Assert.AreEqual("bytes[80-FF]", NodeText.Of(RustNode.OneOf(CharacterSet.Of((0x80, 0xFF)), isBytes: true)));
}
