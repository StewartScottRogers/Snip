using System.Text;

namespace Snip.Eza.Git.Status;

/// <summary>Each file's effect was measured on eza 0.23.5 with the entry it names.</summary>
[TestClass]
public sealed class EffectiveIgnoreLinesTests
{
    [TestMethod]
    [DataRow("*\n!u")]
    [DataRow("*\n!/u")]
    [DataRow("/*\n!/u")]
    [DataRow("d/*\n!d/u")]
    [DataRow("ign/*\n!ign/sub/")]
    [DataRow("*\n!d/**")]
    [DataRow("!*/")]
    [DataRow("u\n!u")]
    [DataRow("a/u\n!u")]
    [DataRow("u\n!a/u")]
    [DataRow("no negation\r\n# at all")]
    public void Of_NegationOfAnEarlierLine_IsKept(string content) => Assert.AreEqual(content, Of(content));

    [TestMethod]
    [DataRow("!u", "")]
    [DataRow("ign/\n!ign/keep\nz", "ign/\nz")]
    [DataRow("d\n!d/s", "d")]
    [DataRow("d\n!u", "d")]
    [DataRow("# u\n\n!u\n", "# u\n\n")]
    [DataRow("[\n!u", "[")]
    [DataRow("U\n!u", "U")]
    [DataRow("[b-a]\n!b", "[b-a]")]
    public void Of_NegationOfNothing_IsLeftOut(string content, string expected) => Assert.AreEqual(expected, Of(content));

    [TestMethod]
    public void Of_IgnoringCase_FindsTheEarlierLineInEitherCase() => Assert.AreEqual("U\n!u\n*.LOG\n!a.log", Of("U\n!u\n*.LOG\n!a.log", ignoresCase: true));

    [TestMethod]
    public void Of_BytesThatAreNotUtf8_PassUnchanged()
    {
        byte[] content = [0xff, (byte)'*', (byte)'\n', (byte)'!', 0xff, (byte)'a'];

        CollectionAssert.AreEqual(content, EffectiveIgnoreLines.Of(content, ignoresCase: false));
    }

    private static string Of(string content, bool ignoresCase = false) =>
        Encoding.UTF8.GetString(EffectiveIgnoreLines.Of(Encoding.UTF8.GetBytes(content), ignoresCase));
}
