using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class RecordValuesTests
{
    [TestMethod]
    public void Text_MapAndArray_GiveJson()
    {
        MillerMap inner = new();
        inner.Put("x", MillerValue.FromInt(1));

        string mapText = RecordValues.Text(MillerValue.FromMap(inner));
        string arrayText = RecordValues.Text(MillerValue.FromArray([MillerValue.True, MillerValue.Null, MillerValue.FromString("s\"\\\u0001")]));

        Assert.AreEqual("{\"x\":1}", mapText);
        Assert.AreEqual("[true,null,\"s\\\"\\\\\\u0001\"]", arrayText);
    }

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

    [TestMethod]
    [DataRow(1e21, "1000000000000000000000")]
    [DataRow(-1e21, "-1000000000000000000000")]
    [DataRow(1.5e-7, "0.00000015")]
    [DataRow(12.5, "12.5")]
    [DataRow(1234567890123456.8, "1234567890123456.8")]
    [DataRow(double.NaN, "NaN")]
    [DataRow(double.PositiveInfinity, "+Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    public void FormatFloatPlain_Value_FormatsAsGo(double value, string expected)
    {
        string text = RecordValues.FormatFloatPlain(value);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void Json_ComputedFloats_UseGoFormatting()
    {
        MillerMap record = new();
        record.Put("f", MillerValue.FromFloat(0.5));
        record.Put("e", MillerValue.Error);

        string json = RecordValues.Json(record);

        Assert.AreEqual("{\"f\":0.5,\"e\":(error)}", json);
    }
}
