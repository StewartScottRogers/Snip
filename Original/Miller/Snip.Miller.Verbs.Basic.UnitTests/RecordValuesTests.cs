using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class RecordValuesTests
{
    [TestMethod]
    public void TryJoinSelected_AllPresent_JoinsWithCommas()
    {
        MillerMap record = VerbRun.Read("a=1,b=x,c=2.5\n")[0];

        bool found = RecordValues.TryJoinSelected(record, ["c", "a"], out string key);

        Assert.IsTrue(found);
        Assert.AreEqual("2.5,1", key);
    }

    [TestMethod]
    public void TryJoinSelected_FieldMissing_GivesFalse()
    {
        MillerMap record = VerbRun.Read("a=1\n")[0];

        bool found = RecordValues.TryJoinSelected(record, ["a", "b"], out _);

        Assert.IsFalse(found);
    }

    /// <summary>Measured: <c>uniq -g</c> groups an array with the string of its text.</summary>
    [TestMethod]
    public void TrySelect_ArrayAndTheStringOfItsText_HaveOneKey()
    {
        MillerMap record = new();
        record.Put("a", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)]));
        record.Put("s", MillerValue.FromString("[1, 2]"));

        RecordValues.TrySelect(record, ["a"], out string arrayKey, out _);
        RecordValues.TrySelect(record, ["s"], out string stringKey, out _);

        Assert.AreEqual(stringKey, arrayKey);
    }

    /// <summary>Measured: <c>uniq -a</c> takes 0x1F and 31, and 1. and 1, for the same value, but not 1.5 and 1.50.</summary>
    [TestMethod]
    [DataRow("0x1F", "31", true)]
    [DataRow("1.", "1", true)]
    [DataRow("1.5", "1.50", false)]
    public void RecordKey_Numbers_AreToldApartAsJson(string left, string right, bool same)
    {
        string leftKey = RecordValues.RecordKey(VerbRun.Read("a=" + left)[0]);
        string rightKey = RecordValues.RecordKey(VerbRun.Read("a=" + right)[0]);

        Assert.AreEqual(same, leftKey == rightKey);
    }

    [TestMethod]
    public void LexicalAscending_DeepArrays_Compare()
    {
        int order = ValueComparers.LexicalAscending(NestedArrays(100_000), NestedArrays(99_999));

        Assert.IsLessThan(0, order);
    }

    [TestMethod]
    public void RecordKey_DeepArrays_IsGiven()
    {
        MillerMap record = new();
        record.Put("a", NestedArrays(100_000));

        string key = RecordValues.RecordKey(record);

        Assert.IsTrue(key.EndsWith("]\n}", StringComparison.Ordinal));
    }

    private static MillerValue NestedArrays(int levels)
    {
        MillerValue value = MillerValue.FromArray([]);
        for (int level = 1; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }

    /// <summary>Measured: <c>uniq -a</c> after <c>put '$b=[$nosuch]'</c> keeps the first record alone, whatever the others hold.</summary>
    [TestMethod]
    public void RecordKey_AbsentInside_IsTheSameForEveryRecord()
    {
        MillerMap first = new();
        first.Put("a", MillerValue.FromArray([MillerValue.Absent]));
        MillerMap second = new();
        second.Put("b", MillerValue.Absent);

        Assert.AreEqual(string.Empty, RecordValues.RecordKey(first));
        Assert.AreEqual(string.Empty, RecordValues.RecordKey(second));
    }
}
