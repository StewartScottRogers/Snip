using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Tests <see cref="LineReplacer"/>.</summary>
[TestClass]
public sealed class LineReplacerTests
{
    [TestMethod]
    public void Apply_WithoutReplacements_ReturnsTheLineAndMatchesUnchanged()
    {
        byte[] line = "alpha\n"u8.ToArray();
        MatchSpan[] matches = [new(0, 5)];
        (byte[] bytes, IReadOnlyList<MatchSpan> spans) = LineReplacer.Apply(line, matches);
        Assert.AreSame(line, bytes);
        Assert.AreSame(matches, spans);
    }

    [TestMethod]
    public void Apply_MatchWithoutAReplacement_KeepsItsBytes()
    {
        (byte[] bytes, IReadOnlyList<MatchSpan> spans) = LineReplacer.Apply(
            "ab cd ef\n"u8.ToArray(),
            [new MatchSpan(0, 2, "XYZ"u8.ToArray()), new MatchSpan(3, 5)]);
        Assert.AreEqual("XYZ cd ef\n", Encoding.UTF8.GetString(bytes));
        CollectionAssert.AreEqual(new[] { new MatchSpan(0, 3), new MatchSpan(4, 6) }, spans.ToArray());
    }
}
