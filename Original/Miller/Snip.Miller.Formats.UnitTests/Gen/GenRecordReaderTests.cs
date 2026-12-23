using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Gen;

/// <summary>Each expected value was measured with mlr 6.24.0: <c>mlr --gen-start ... --gen-step ... --gen-stop ... head -n 4</c>.</summary>
[TestClass]
public sealed class GenRecordReaderTests
{
    [TestMethod]
    [DataRow("1", "1", "3", "1 2 3")]
    [DataRow("3", "1", "3", "3", DisplayName = "start is stop")]
    [DataRow("4", "1", "3", "", DisplayName = "start is past stop")]
    [DataRow("5", "-2", "1", "5 3 1", DisplayName = "counting down")]
    [DataRow("0", "-1.5", "-3", "0 -1.5 -3", DisplayName = "counting down by a fraction")]
    [DataRow("0x10", "1", "18", "0x10 17 18", DisplayName = "the start keeps its text")]
    [DataRow("1.50", "0.25", "2", "1.50 1.75 2")]
    [DataRow("1", "0.1", "1.35", "1 1.1 1.2000000000000002 1.3000000000000003")]
    [DataRow("4", "-0.0", "3", "", DisplayName = "minus zero counts up")]
    [DataRow("1", "0", "3", "1 1 1 1", DisplayName = "step 0 never ends")]
    [DataRow("9223372036854775806", "1", "9223372036854775807", "9223372036854775806 9223372036854775807 9223372036854776000 9223372036854776000", DisplayName = "overflow gives a float")]
    [DataRow("-9223372036854775807", "-1", "-9223372036854775808", "-9223372036854775807 -9223372036854775808 -9223372036854776000 -9223372036854776000", DisplayName = "underflow gives a float")]
    public void ReadRecords_Numbers_CountAsMillerDoes(string start, string step, string stop, string expected)
    {
        GenReaderOptions options = new() { Start = start, Step = step, Stop = stop };

        IEnumerable<string> values = Read(options).Take(4).Select(record => record.Get("i").OutputText);

        Assert.AreEqual(expected, string.Join(' ', values));
    }

    [TestMethod]
    public void ReadRecords_FieldName_NamesTheOneField()
    {
        MillerMap record = Read(new GenReaderOptions { FieldName = "k" }).First();

        Assert.AreEqual("k", record.Names.Single());
    }

    [TestMethod]
    public void ReadRecords_DefaultOptions_CountFromOneToAHundred()
    {
        MillerMap[] records = [.. Read(new GenReaderOptions())];

        Assert.HasCount(100, records);
        Assert.AreEqual("100", records[^1].Get("i").OutputText);
    }

    [TestMethod]
    [DataRow("x", "y", "z", "start \"x\"")]
    [DataRow("1", "y", "z", "step \"y\"")]
    [DataRow("1", "1", "", "stop \"\"")]
    [DataRow("007", "1", "9", "start \"007\"")]
    [DataRow("1", "1", "true", "stop \"true\"")]
    [DataRow("NaN", "1", "3", "start \"NaN\"")]
    public void ReadRecords_ValueThatIsNoNumber_ThrowsMillersMessage(string start, string step, string stop, string expected)
    {
        GenReaderOptions options = new() { Start = start, Step = step, Stop = stop };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => Read(options).First());

        Assert.AreEqual($"mlr: gen: {expected} is not parseable as number", error.Message);
    }

    [TestMethod]
    public void ReadRecords_OctalInference_ReadsALeadingZero()
    {
        GenReaderOptions options = new() { Start = "010", Stop = "9" };

        IEnumerable<string> values = new GenRecordReader(options, text => MillerValue.InferFromText(text, leadingZeroIsOctal: true))
            .ReadRecords(TextReader.Null, TextWriter.Null).Select(record => record.Get("i").OutputText);

        Assert.AreEqual("010 9", string.Join(' ', values));
    }

    private static IEnumerable<MillerMap> Read(GenReaderOptions options) =>
        new GenRecordReader(options, MillerValue.InferFromText).ReadRecords(TextReader.Null, TextWriter.Null);
}
