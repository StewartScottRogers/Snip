using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins LineDiff's hunks: Myers' edit script, then xdiff's sliding of each change.</summary>
[TestClass]
public sealed class LineDiffTests
{
    [TestMethod]
    [DataRow("a b c", "a b c", "")]
    [DataRow("", "a b", "0,0+1,2")]
    [DataRow("a b", "", "1,2+0,0")]
    [DataRow("a b", "a", "2,1+1,0")]
    [DataRow("a", "a b", "1,0+2,1")]
    [DataRow("a b c", "a x c", "2,1+2,1")]
    [DataRow("x a b", "a b x", "1,1+0,0 3,0+3,1")]
    [DataRow("a x x b", "a x x x b", "3,0+4,1")]
    [DataRow("a x b x c", "a x b x x c", "4,0+5,1")]
    [DataRow("c a b a b d", "c a b d", "4,2+3,0")]
    [DataRow("a b a b", "a b X a b", "2,0+3,1")]
    [DataRow("p a q a", "a a", "1,1+0,0 3,1+1,0")]
    [DataRow("a b a b a b", "a b Z a b", "3,2+3,1")]
    public void Compare_Lines_GivesXdiffHunks(string oldText, string newText, string expected)
    {
        IReadOnlyList<DiffHunk> hunks = LineDiff.Compare(Split(oldText), Split(newText));

        Assert.AreEqual(expected, string.Join(" ", hunks.Select(h => $"{h.OldStart},{h.OldLines}+{h.NewStart},{h.NewLines}")));
    }

    [TestMethod]
    public void Compare_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LineDiff.Compare(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => LineDiff.Compare([], null!));
    }

    private static string[] Split(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
