using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class TallyValueReaderTests
{
    private static readonly TallyValueReader Reader = new(new VerbTestRun(RankVerb.Entry).Surroundings());

    [TestMethod]
    public void NumberOf_Map_StopsWithItsJsonOverSeveralLines()
    {
        MillerMap inner = new();
        inner.Put("c", MillerValue.FromInt(2));
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        map.Put("b", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromMap(inner)]));

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => Reader.NumberOf(MillerValue.FromMap(map)));

        Assert.AreEqual("mlr: couldn't parse \"{\n  \"a\": 1,\n  \"b\": [\n    1,\n    {\n      \"c\": 2\n    }\n  ]\n}\" as number.", exception.StandardErrorText);
    }

    [TestMethod]
    public void GroupingKeyOf_ValuesWithCommas_JoinsTheirTexts()
    {
        MillerMap record = new();
        record.Put("a", MillerValue.FromString("1,2"));
        record.Put("b", MillerValue.FromInt(3));

        Assert.AreEqual("1,2,3", Reader.GroupingKeyOf(record, ["a", "b"]));
        Assert.AreEqual(string.Empty, Reader.GroupingKeyOf(record, []));
        Assert.IsNull(Reader.GroupingKeyOf(record, ["a", "c"]));
    }
}
