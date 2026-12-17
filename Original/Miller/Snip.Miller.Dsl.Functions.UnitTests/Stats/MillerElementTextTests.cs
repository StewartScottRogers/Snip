using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

[TestClass]
public sealed class MillerElementTextTests
{
    [TestMethod]
    public void Of_Scalars_GivesTheirOwnText()
    {
        Assert.AreEqual("abc", MillerElementText.Of(Text("abc")));
        Assert.AreEqual("1.0", MillerElementText.Of(Number("1.0")));
        Assert.AreEqual("true", MillerElementText.Of(MillerValue.True));
        Assert.AreEqual("(error)", MillerElementText.Of(MillerValue.Error));
    }

    [TestMethod]
    public void Of_StringInCollection_EscapesJsonSpecials() =>
        Assert.AreEqual("[\"q\\\"b\\\\n\\nr\\rt\\tc\\u0001\"]", MillerElementText.Of(Array(Text("q\"b\\n\nr\rt\tc\u0001"))));

    [TestMethod]
    public void Of_NestedCollections_IndentsTwoSpacesALevel() =>
        Assert.AreEqual(
            "{\n  \"a\": [\n    {},\n    [1, true, (error)]\n  ]\n}",
            MillerElementText.Of(Map(("a", Array(Map(), Array(Number("1"), MillerValue.True, MillerValue.Error))))));
}
