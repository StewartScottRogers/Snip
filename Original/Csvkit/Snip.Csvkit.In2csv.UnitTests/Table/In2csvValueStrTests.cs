using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>
/// agate 1.14.2's <c>cast</c> of values that are not strings, pinned from <c>agate/data_types/boolean.py</c>
/// lines 39-60, <c>number.py</c> lines 61-75, <c>text.py</c> lines 26-32 and the string-only <c>TimeDelta</c>,
/// <c>Date</c> and <c>DateTime</c>.
/// </summary>
[TestClass]
public sealed class In2csvValueStrTests
{
    private static readonly AgateBoolean Boolean = new();
    private static readonly AgateNumber Number = new();
    private static readonly AgateText Text = new();

    [TestMethod]
    public void Cast_ToBoolean_TakesBoolsAndOnesAndZeroes()
    {
        Assert.AreEqual(true, In2csvValueStr.Cast.Cast(Boolean, true));
        Assert.AreEqual(true, In2csvValueStr.Cast.Cast(Boolean, BigInteger.One));
        Assert.AreEqual(false, In2csvValueStr.Cast.Cast(Boolean, BigInteger.Zero));
        Assert.AreEqual(true, In2csvValueStr.Cast.Cast(Boolean, PythonDecimal.Parse("1.00")));
        Assert.AreEqual(true, In2csvValueStr.Cast.Cast(Boolean, PythonDecimal.Parse("0.1E+1")));
        Assert.AreEqual(false, In2csvValueStr.Cast.Cast(Boolean, PythonDecimal.Parse("-0.0")));
        Assert.AreEqual(true, In2csvValueStr.Cast.Cast(Boolean, "yes"));
        Assert.IsNull(In2csvValueStr.Cast.Cast(Boolean, null));
    }

    [TestMethod]
    [DataRow("2", DisplayName = "An int other than 0 or 1")]
    [DataRow("10", DisplayName = "A Decimal 10")]
    [DataRow("-1", DisplayName = "A Decimal -1")]
    [DataRow("1.5", DisplayName = "A Decimal 1.5")]
    [DataRow("float", DisplayName = "A float")]
    public void Test_ToBoolean_RefusesOtherNumbers(string value)
    {
        object number = value switch
        {
            "2" => new BigInteger(2),
            "float" => 1.0,
            _ => PythonDecimal.Parse(value),
        };

        Assert.IsFalse(In2csvValueStr.Cast.Test(Boolean, number));
    }

    [TestMethod]
    public void Cast_ToNumber_TakesDecimalsIntsFloatsAndBools()
    {
        Assert.AreEqual("1.50", In2csvValueStr.Cast.Cast(Number, PythonDecimal.Parse("1.50"))!.ToString());
        Assert.AreEqual("12", In2csvValueStr.Cast.Cast(Number, new BigInteger(12))!.ToString());
        Assert.AreEqual("1E+16", In2csvValueStr.Cast.Cast(Number, 1e16)!.ToString());
        Assert.AreEqual("NaN", In2csvValueStr.Cast.Cast(Number, double.NaN)!.ToString());
        Assert.AreEqual("1", In2csvValueStr.Cast.Cast(Number, true)!.ToString());
        Assert.AreEqual("0", In2csvValueStr.Cast.Cast(Number, false)!.ToString());
        Assert.IsFalse(In2csvValueStr.Cast.Test(Number, new List<object?>()));
    }

    [TestMethod]
    public void Cast_ToText_IsStr()
    {
        Assert.AreEqual("True", In2csvValueStr.Cast.Cast(Text, true));
        Assert.AreEqual("1.50", In2csvValueStr.Cast.Cast(Text, PythonDecimal.Parse("1.50")));
        Assert.AreEqual("0.5", In2csvValueStr.Cast.Cast(Text, 0.5));
        Assert.AreEqual("7", In2csvValueStr.Cast.Cast(Text, new BigInteger(7)));
    }

    [TestMethod]
    public void Test_StringOnlyTypes_RefuseOtherValues()
    {
        AgateDataType[] types = [new AgateTimeDelta(), new AgateDate(), new AgateDateTime()];

        Assert.IsTrue(types.All(type => !In2csvValueStr.Cast.Test(type, BigInteger.One)));
        Assert.IsTrue(types.All(type => In2csvValueStr.Cast.Test(type, null)));
    }

    [TestMethod]
    public void Str_DatesTimesAndBytes_AreWhatPythonPrints()
    {
        Assert.AreEqual("2023-01-02", In2csvValueStr.Str(new PythonDate(new DateOnly(2023, 1, 2))));
        Assert.AreEqual("2023-01-02 03:04:05", In2csvValueStr.Str(new PythonDateTime(new DateTime(2023, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null)));
        Assert.AreEqual("03:04:05", In2csvValueStr.Str(new PythonTime(3, 4, 5, 0)));
        Assert.AreEqual("1 day, 0:00:00", In2csvValueStr.Str(new PythonTimeDelta(1, 0, 0)));
        Assert.AreEqual("b'x'", In2csvValueStr.Str(new byte[] { 0x78 }));
        Assert.AreEqual("None", In2csvValueStr.Str(null));
    }

    [TestMethod]
    public void Cast_DateTimeValues_TakeTheirOwnTypes()
    {
        PythonDate date = new(new DateOnly(2023, 1, 2));
        PythonDateTime dateTime = new(new DateTime(2023, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null);
        PythonTimeDelta delta = new(0, 5, 0);

        Assert.AreSame(date, In2csvValueStr.Cast.Cast(new AgateDate(), date));
        Assert.AreSame(dateTime, In2csvValueStr.Cast.Cast(new AgateDateTime(), dateTime));
        Assert.AreEqual("2023-01-02T00:00:00", ((PythonDateTime)In2csvValueStr.Cast.Cast(new AgateDateTime(), date)!).IsoFormat());
        Assert.AreSame(delta, In2csvValueStr.Cast.Cast(new AgateTimeDelta(), delta));
        Assert.AreEqual("2023-01-02 03:04:05", In2csvValueStr.Cast.Cast(Text, dateTime));
    }

    [TestMethod]
    public void Test_DateTimeValues_AreRefusedByOtherTypes()
    {
        PythonDateTime dateTime = new(new DateTime(2023, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null);
        PythonTime time = new(1, 2, 3, 0);

        Assert.IsFalse(In2csvValueStr.Cast.Test(new AgateDate(), dateTime));
        Assert.IsFalse(In2csvValueStr.Cast.Test(new AgateDateTime(), time));
        Assert.IsFalse(In2csvValueStr.Cast.Test(Boolean, time));
        Assert.IsFalse(In2csvValueStr.Cast.Test(Number, time));
        Assert.AreEqual("Can not convert value 01:02:03 to bool.", Assert.ThrowsExactly<AgateCastException>(() => In2csvValueStr.Cast.Cast(Boolean, time)).Message);
    }

    [TestMethod]
    public void Cast_UnknownType_IsRefused()
    {
        Assert.IsFalse(In2csvValueStr.Cast.Test(new UnknownType(), BigInteger.One));
    }

    private sealed class UnknownType() : AgateDataType(null)
    {
        public override object? Cast(string? value) => value;
    }
}
