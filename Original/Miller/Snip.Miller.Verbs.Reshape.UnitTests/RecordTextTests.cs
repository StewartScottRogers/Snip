using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class RecordTextTests
{
    [TestMethod]
    public void Of_Scalar_GivesOutputText()
    {
        string text = RecordText.Of(MillerValue.InferFromText("0xff"));

        Assert.AreEqual("0xff", text);
    }

    [TestMethod]
    public void Of_Map_GivesJson()
    {
        MillerMap map = new();
        map.Put("c", MillerValue.InferFromText("2"));

        string text = RecordText.Of(MillerValue.FromMap(map));

        Assert.AreEqual("{\n  \"c\": 2\n}", text);
    }

    [TestMethod]
    public void Of_Array_GivesJson()
    {
        string text = RecordText.Of(MillerValue.FromArray([MillerValue.InferFromText("1")]));

        Assert.AreEqual("[1]", text);
    }

    [TestMethod]
    public void NamesJoined_LeavingOneOut_JoinsTheRestWithCommas()
    {
        MillerMap record = DkvpText.Read("a=1,b=2,c=3")[0];

        string joined = RecordText.NamesJoined(record, "b");

        Assert.AreEqual("a,c", joined);
    }

    [TestMethod]
    public void ValuesJoined_LeavingOneOut_JoinsTheRestWithCommas()
    {
        MillerMap record = DkvpText.Read("a=1,b=2,c=3")[0];

        string joined = RecordText.ValuesJoined(record, "a");

        Assert.AreEqual("2,3", joined);
    }

    [TestMethod]
    public void ValuesJoined_LeavingNoneOut_JoinsAll()
    {
        MillerMap record = DkvpText.Read("a=1,b=,c=3")[0];

        string joined = RecordText.ValuesJoined(record, null);

        Assert.AreEqual("1,,3", joined);
    }

    [TestMethod]
    public void Of_ArraysNested3000Deep_GivesEveryLevel()
    {
        string text = RecordText.Of(NestedArrays(3_000));

        Assert.AreEqual(2 * 3_000 * 3_000, text.Length);
    }

    [TestMethod]
    public void ValuesJoined_DeepArrays_AreInLineWithTheirSize()
    {
        MillerMap record = new();
        record.Put("a", NestedArrays(100_000));

        string joined = RecordText.ValuesJoined(record, null);

        Assert.IsLessThan(30_000_000, joined.Length);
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
}
