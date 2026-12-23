using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>A value nested 100,000 deep, which a walk that calls itself cannot survive.</summary>
[TestClass]
public sealed class DeeplyNestedFlattenTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void Flatten_DeepArrays_JoinsEveryPosition()
    {
        MillerValue value = MillerValue.FromInt(7);
        for (int level = 0; level < Levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        MillerMap record = new();
        record.Put("a", value);

        MillerMap flattened = RecordFlattener.Flatten(record, ".");

        Assert.IsTrue(flattened.Names.Single() == DeepName());
        Assert.AreEqual(7, flattened.Get(DeepName()).IntValue);
    }

    [TestMethod]
    public void Unflatten_DeepName_NestsAsManyArrays()
    {
        MillerMap record = new();
        record.Put(DeepName(), MillerValue.FromInt(7));

        MillerValue value = new RecordUnflattener(".", TextWriter.Null).Unflatten(record).Get("a");

        int levels = 0;
        for (; value.Kind == MillerValueKind.Array; levels++)
        {
            value = value.ArrayValue.Single();
        }

        Assert.AreEqual(Levels, levels);
        Assert.AreEqual(7, value.IntValue);
    }

    private static string DeepName() => "a" + string.Concat(Enumerable.Repeat(".1", Levels));
}
