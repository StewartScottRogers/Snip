using Snip.Jq.Evaluator.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>Finding text a part at a time gives what one search gives.</summary>
[TestClass]
public sealed class JqTextSearchTests
{
    [TestMethod]
    [DataRow("abcabc", "bc", 0, 1)]
    [DataRow("abcabc", "bc", 2, 4)]
    [DataRow("abcabc", "bc", 5, -1)]
    [DataRow("abc", "abcd", 0, -1)]
    [DataRow("abc", "abc", 0, 0)]
    [DataRow("abc", "c", 3, -1)]
    [DataRow("abc", "", 1, 1)]
    public void IndexOf_AnyText_IsTheSameWhetherItCanBeCancelledOrNot(string text, string wanted, int start, int expected)
    {
        using CancellationTokenSource cancelling = new();

        Assert.AreEqual(expected, JqTextSearch.IndexOf(text, wanted, start, CancellationToken.None));
        Assert.AreEqual(expected, JqTextSearch.IndexOf(text, wanted, start, cancelling.Token));
    }

    /// <summary>A part has 1,024 places for a text this long, so each of these is found in, or across the end of, a later part.</summary>
    [TestMethod]
    [DataRow(1022)]
    [DataRow(1023)]
    [DataRow(1024)]
    [DataRow(1025)]
    [DataRow(5000)]
    public void IndexOf_LongText_IsFoundInALaterPart(int place)
    {
        using CancellationTokenSource cancelling = new();
        string wanted = new('a', 1 << 16);
        string text = string.Concat(new string('b', place), wanted, "b");

        Assert.AreEqual(place, JqTextSearch.IndexOf(text, wanted, 0, cancelling.Token));
        Assert.AreEqual(-1, JqTextSearch.IndexOf(text, wanted, place + 1, cancelling.Token));
    }

    [TestMethod]
    [DataRow("a,b,,c", ",", "a|b||c")]
    [DataRow(",a,", ",", "|a|")]
    [DataRow("aaa", "aa", "|a")]
    [DataRow("abc", "x", "abc")]
    [DataRow("a😀b", "", "a|😀|b")]
    [DataRow("", ",", "")]
    public void Split_AnyText_IsTheSameWhetherItCanBeCancelledOrNot(string text, string separator, string expected)
    {
        using CancellationTokenSource cancelling = new();

        Assert.AreEqual(expected, string.Join('|', JqTextSearch.Split(text, separator, CancellationToken.None)));
        Assert.AreEqual(expected, string.Join('|', JqTextSearch.Split(text, separator, cancelling.Token)));
    }

    [TestMethod]
    public void Methods_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqTextSearch.IndexOf(null!, "a", 0, CancellationToken.None));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqTextSearch.IndexOf("a", null!, 0, CancellationToken.None));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqTextSearch.Split(null!, "a", CancellationToken.None));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqTextSearch.Split("a", null!, CancellationToken.None));
    }
}
