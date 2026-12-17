using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>Pins csvkit 2.2.0's <c>make_default_headers</c> (<c>csvkit/cli.py</c> lines 480-484) over agate 1.14.2's <c>letter_name</c>.</summary>
[TestClass]
public sealed class DefaultHeadersTests
{
    [TestMethod]
    [DataRow(0, "a")]
    [DataRow(25, "z")]
    [DataRow(26, "aa")]
    [DataRow(27, "bb")]
    [DataRow(52, "aaa")]
    public void LetterName_Index_RepeatsTheLetterPerRoundOfTwentySix(int index, string expected)
    {
        Assert.AreEqual(expected, DefaultHeaders.LetterName(index));
    }

    [TestMethod]
    public void Make_Count_IsATupleOfLetterNames()
    {
        ColumnNames names = DefaultHeaders.Make(3);

        Assert.IsTrue(names.IsTuple);
        CollectionAssert.AreEqual(new object?[] { "a", "b", "c" }, names.Names.ToArray());
    }
}
