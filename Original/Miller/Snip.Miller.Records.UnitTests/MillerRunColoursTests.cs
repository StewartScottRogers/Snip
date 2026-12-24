namespace Snip.Miller.Records;

/// <summary>How a run's colours show in the text of maps and arrays, measured with mlr 6.24.0's <c>-C</c>, and that they stay within the run.</summary>
[TestClass]
public sealed class MillerRunColoursTests
{
    private const string Plain = "{\n  \"a\": \"x\",\n  \"b\": [1, true]\n}";
    private const string Coloured = "{\n  <n>\"a\"\u001b[0m: <v>\"x\"\u001b[0m,\n  <n>\"b\"\u001b[0m: [<v>1\u001b[0m, <v>true\u001b[0m]\n}";

    [TestMethod]
    public void Of_MapInARunWithColours_ColoursKeysAndScalars()
    {
        using MillerRunColours run = MillerRunColours.StartRun();
        Assert.AreEqual(Plain, MillerValueString.Of(Map()));

        run.Colours = new("<n>", "<v>");

        Assert.AreEqual(Coloured, MillerValueString.Of(Map()));
        Assert.AreEqual(Coloured, MillerValueString.KeyOf(Map()));
        Assert.AreEqual(Coloured.Length, MillerValueString.CodePointLengthOf(Map()));
    }

    [TestMethod]
    public void Of_ScalarInARunWithColours_IsPlain()
    {
        using MillerRunColours run = MillerRunColours.StartRun();
        run.Colours = new("<n>", "<v>");

        Assert.AreEqual("x", MillerValueString.Of(MillerValue.FromString("x")));
    }

    [TestMethod]
    public void NameAndValue_EmptyText_IsTheStartAndTheReset()
    {
        MillerTextColours colours = new("<n>", string.Empty);

        Assert.AreEqual("<n>\u001b[0m", colours.Name(string.Empty));
        Assert.AreEqual("\u001b[0m", colours.Value(string.Empty));
    }

    [TestMethod]
    public void StartRun_InsideAnotherRun_HasNoColoursAndGivesTheOuterOnesBack()
    {
        Assert.IsNull(MillerRunColours.Current);
        using (MillerRunColours outer = MillerRunColours.StartRun())
        {
            outer.Colours = new("<n>", "<v>");
            using (MillerRunColours.StartRun())
            {
                Assert.IsNull(MillerRunColours.Current);
            }

            Assert.AreSame(outer.Colours, MillerRunColours.Current);
        }

        Assert.IsNull(MillerRunColours.Current);
    }

    private static MillerValue Map()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromString("x"));
        map.Put("b", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.True]));
        return MillerValue.FromMap(map);
    }
}
