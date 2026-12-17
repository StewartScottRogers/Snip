using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>JQ_COLORS as jq-1.8.2 reads it, measured with <c>JQ_COLORS=... jq -C -c . &lt;&lt;&lt; '{"a":[1,null],"b":"s"}'</c>.</summary>
[TestClass]
public sealed class JqColoursTests
{
    [TestMethod]
    public void Default_IsJqsMeasuredDefaultPalette()
    {
        JqColours colours = JqColours.Default;

        Assert.AreEqual(
            "\e[0;90m|\e[0;39m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m",
            Describe(colours));
    }

    [TestMethod]
    public void TryParse_Unset_KeepsTheDefaults()
    {
        Assert.IsTrue(JqColours.TryParse(null, out JqColours colours));

        Assert.AreSame(JqColours.Default, colours);
    }

    [TestMethod]
    [DataRow("1:2:3:4:5:31:32:33", "\e[1m|\e[2m|\e[3m|\e[4m|\e[5m|\e[31m|\e[32m|\e[33m")]
    [DataRow("1:2:3:4:5:31:32", "\e[1m|\e[2m|\e[3m|\e[4m|\e[5m|\e[31m|\e[32m|\e[1;34m")]
    [DataRow("0;31", "\e[0;31m|\e[0;39m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m")]
    [DataRow("::", "\e[m|\e[m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m")]
    [DataRow("1:", "\e[1m|\e[0;39m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m")]
    [DataRow("1:2:3:4:5:6:7:8:9", "\e[1m|\e[2m|\e[3m|\e[4m|\e[5m|\e[6m|\e[7m|\e[8m")]
    [DataRow("111111111111111111111111111111", "\e[111111111111111111111111111111m|\e[0;39m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m")]
    [DataRow("", "\e[0;90m|\e[0;39m|\e[0;39m|\e[0;39m|\e[0;32m|\e[1;39m|\e[1;39m|\e[1;34m")]
    public void TryParse_ValidValue_SetsEachFieldInOrder(string specification, string expected)
    {
        Assert.IsTrue(JqColours.TryParse(specification, out JqColours colours));

        Assert.AreEqual(expected, Describe(colours));
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow("1:x")]
    [DataRow("1;2:3x")]
    public void TryParse_InvalidValue_FailsAndKeepsEveryDefault(string specification)
    {
        Assert.IsFalse(JqColours.TryParse(specification, out JqColours colours));

        Assert.AreSame(JqColours.Default, colours);
    }

    [TestMethod]
    public void For_EachKind_GivesItsSequence()
    {
        Assert.IsTrue(JqColours.TryParse("1:2:3:4:5:6:7:8", out JqColours colours));

        string described = string.Join(
            "|",
            colours.For(JqValue.Null),
            colours.For(JqValue.False),
            colours.For(JqValue.True),
            colours.For(new JqNumber(1)),
            colours.For(new JqString("s")),
            colours.For(new JqArray([])),
            colours.For(new JqObject([])));

        Assert.AreEqual("\e[1m|\e[2m|\e[3m|\e[4m|\e[5m|\e[6m|\e[7m", described);
    }

    private static string Describe(JqColours colours)
    {
        return string.Join("|", colours.Null, colours.False, colours.True, colours.Number, colours.String, colours.Array, colours.Object, colours.ObjectKey);
    }
}
