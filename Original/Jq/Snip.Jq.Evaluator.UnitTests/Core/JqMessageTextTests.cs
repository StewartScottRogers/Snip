using Snip.Jq.Evaluator.Core;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// The stderr text of debug, stderr and halt_error, measured byte for byte from jq-1.8.2: its Windows build writes
/// CR LF (and turns each LF inside a raw string into CR LF), Linux and macOS write LF.
/// </summary>
[TestClass]
public sealed class JqMessageTextTests
{
    private static readonly JqObject Object = new([new("a", new JqArray([new JqNumber(1), new JqString("é")]))]);

    [TestMethod]
    [DataRow("\r\n")]
    [DataRow("\n")]
    public void Debug_Values_WriteTheDebugArrayAndANewline(string newline)
    {
        string actual = JqMessageText.Debug(new JqNumber(1), new JqDumpOptions(), newline) + JqMessageText.Debug(Object, new JqDumpOptions(), newline);

        Assert.AreEqual($"[\"DEBUG:\",1]{newline}[\"DEBUG:\",{{\"a\":[1,\"é\"]}}]{newline}", actual);
    }

    [TestMethod]
    public void Debug_SortKeys_AppliesTheOutputOptions()
    {
        JqObject unsorted = new([new("b", JqValue.Null), new("a", JqValue.Null)]);

        string actual = JqMessageText.Debug(unsorted, new JqDumpOptions { SortKeys = true }, "\n");

        Assert.AreEqual("[\"DEBUG:\",{\"a\":null,\"b\":null}]\n", actual);
    }

    [TestMethod]
    [DataRow("\r\n")]
    [DataRow("\n")]
    public void Stderr_Values_WritesStringsRawAndOthersAsJsonWithNoNewline(string newline)
    {
        string actual = JqMessageText.Stderr(new JqString("a\nb"), newline) + JqMessageText.Stderr(new JqObject([new("a", new JqNumber(1))]), newline) + JqMessageText.Stderr(new JqNumber(1), newline);

        Assert.AreEqual($"a{newline}b{{\"a\":1}}1", actual);
    }

    [TestMethod]
    [DataRow("\r\n")]
    [DataRow("\n")]
    public void HaltMessage_EachKind_MatchesJq(string newline)
    {
        string text = JqMessageText.HaltMessage(new JqHalt(5, new JqString("bye\n")), newline);
        string json = JqMessageText.HaltMessage(new JqHalt(5, new JqObject([new("a", new JqNumber(1))])), newline);
        string none = JqMessageText.HaltMessage(new JqHalt(3, JqValue.Null), newline);

        Assert.AreEqual($"bye{newline}", text);
        Assert.AreEqual($"{{\"a\":1}}{newline}", json);
        Assert.AreEqual(string.Empty, none);
    }

    [TestMethod]
    public void Methods_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.Debug(null!, new JqDumpOptions(), "\n"));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.Debug(JqValue.Null, null!, "\n"));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.Debug(JqValue.Null, new JqDumpOptions(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.Stderr(null!, "\n"));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.Stderr(JqValue.Null, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.HaltMessage(null!, "\n"));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMessageText.HaltMessage(new JqHalt(0, JqValue.Null), null!));
    }
}
