namespace Snip.Miller.Records;

[TestClass]
public sealed class MapArrayifierTests
{
    [TestMethod]
    public void Arrayify_MapsKeyedFromOne_BecomeArraysAtEveryLevel()
    {
        MillerValue value = Map(("1", Map(("1", MillerValue.FromInt(5)), ("2", MillerValue.FromInt(6)))), ("2", MillerValue.Empty));

        MillerValue converted = MapArrayifier.Arrayify(value);

        Assert.AreEqual(MillerValueKind.Array, converted.Kind);
        Assert.AreEqual(6, converted.ArrayValue[0].ArrayValue[1].IntValue);
        Assert.AreSame(MillerValue.Empty, converted.ArrayValue[1]);
    }

    [TestMethod]
    public void Arrayify_OtherMaps_StayMapsAroundWhatIsConverted()
    {
        MillerValue value = MillerValue.FromArray([Map(("a", Map(("1", MillerValue.True)))), Map(("2", MillerValue.True)), Map()]);

        IReadOnlyList<MillerValue> converted = MapArrayifier.Arrayify(value).ArrayValue;

        Assert.AreEqual(MillerValueKind.Array, converted[0].MapValue.Get("a").Kind);
        Assert.AreEqual(MillerValueKind.Map, converted[1].Kind);
        Assert.AreEqual(MillerValueKind.Map, converted[2].Kind);
    }

    [TestMethod]
    public void Arrayify_Scalar_IsSameValue() => Assert.AreSame(MillerValue.True, MapArrayifier.Arrayify(MillerValue.True));

    [TestMethod]
    public void Arrayify_HundredThousandLevels_ConvertsEveryLevel()
    {
        const int levels = 100_000;
        MillerValue value = MillerValue.FromInt(7);
        for (int level = 0; level < levels; level++)
        {
            value = Map(("1", value));
        }

        value = MapArrayifier.Arrayify(value);

        for (int level = 0; level < levels; level++)
        {
            value = value.ArrayValue.Single();
        }

        Assert.AreEqual(7, value.IntValue);
    }

    private static MillerValue Map(params (string Name, MillerValue Value)[] entries)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in entries)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }
}
