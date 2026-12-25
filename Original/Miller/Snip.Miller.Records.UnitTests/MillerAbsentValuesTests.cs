namespace Snip.Miller.Records;

[TestClass]
public sealed class MillerAbsentValuesTests
{
    [TestMethod]
    public void IsIn_ScalarsAndCollections_FindsOnlyAnAbsent()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        map.Put("b", MillerValue.FromArray([MillerValue.Error, MillerValue.FromString("(absent)")]));
        Assert.IsFalse(MillerAbsentValues.IsIn(MillerValue.FromMap(map)));

        map.Put("c", MillerValue.FromArray([MillerValue.Absent, MillerValue.True]));
        Assert.IsTrue(MillerAbsentValues.IsIn(MillerValue.FromMap(map)));
        Assert.IsTrue(MillerAbsentValues.IsIn(MillerValue.Absent));
    }

    [TestMethod]
    public void IsIn_DeeplyNested_EndsWithoutOverflow()
    {
        MillerValue value = MillerValue.Absent;
        for (int level = 0; level < 100_000; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        Assert.IsTrue(MillerAbsentValues.IsIn(value));
    }
}
