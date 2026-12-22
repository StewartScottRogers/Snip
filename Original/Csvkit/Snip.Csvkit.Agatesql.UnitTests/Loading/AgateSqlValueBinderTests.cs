using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Pins SQLAlchemy 2.1.10's bind processors for agate's values on the <c>sqlite</c> dialect.</summary>
[TestClass]
public sealed class AgateSqlValueBinderTests
{
    /// <summary>None is NULL for every type.</summary>
    [TestMethod]
    public void Bind_None_IsNull()
    {
        Assert.IsTrue(AgateSqlValueBinder.Bind(null).IsNull);
    }

    /// <summary><c>Boolean.bind_processor</c> (<c>sql/sqltypes.py</c> lines 2250-2266): <c>int(value)</c>.</summary>
    [TestMethod]
    [DataRow(true, 1L)]
    [DataRow(false, 0L)]
    public void Bind_Boolean_IsOneOrZero(bool value, long expected)
    {
        Assert.AreEqual(expected, AgateSqlValueBinder.Bind(value).Integer);
    }

    /// <summary><c>processors.to_float</c> (<c>engine/_processors_cy.py</c> lines 50-53): digits past a double's are lost.</summary>
    [TestMethod]
    [DataRow("1.123", 1.123)]
    [DataRow("-40", -40.0)]
    [DataRow("0.1234567890123456789", 0.12345678901234568)]
    [DataRow("1E+400", double.PositiveInfinity)]
    [DataRow("-Infinity", double.NegativeInfinity)]
    public void Bind_Number_IsAFloat(string number, double expected)
    {
        Assert.AreEqual(expected, AgateSqlValueBinder.Bind(AgateTables.Number(number)).Real);
    }

    /// <summary><c>float(Decimal('NaN'))</c> is a NaN, which SQLite stores as NULL.</summary>
    [TestMethod]
    public void Bind_QuietNaN_IsNull()
    {
        Assert.IsTrue(AgateSqlValueBinder.Bind(AgateTables.Number("NaN")).IsNull);
    }

    /// <summary>CPython 3.14.0 <c>Modules/_decimal/_decimal.c</c> line 3949.</summary>
    [TestMethod]
    public void Bind_SignallingNaN_IsValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlValueBinder.Bind(AgateTables.Number("sNaN")));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("cannot convert signaling NaN to float", error.Message);
    }

    /// <summary><c>dialects/sqlite/base.py</c> line 1323: the year has four digits.</summary>
    [TestMethod]
    public void Bind_Date_IsIsoText()
    {
        Assert.AreEqual("0987-01-02", AgateSqlValueBinder.Bind(new PythonDate(new DateOnly(987, 1, 2))).Text);
    }

    /// <summary><c>dialects/sqlite/base.py</c> lines 1208-1211: six digits of microseconds always, and no UTC offset.</summary>
    [TestMethod]
    public void Bind_DateTime_HasMicrosecondsAndNoOffset()
    {
        DateTime local = new DateTime(2015, 11, 4, 12, 22, 0).AddMicroseconds(1234);

        Assert.AreEqual("2015-11-04 12:22:00.000000", AgateSqlValueBinder.Bind(new PythonDateTime(new DateTime(2015, 11, 4, 12, 22, 0), null)).Text);
        Assert.AreEqual("2015-11-04 12:22:00.001234", AgateSqlValueBinder.Bind(new PythonDateTime(local, TimeSpan.FromHours(-7))).Text);
    }

    /// <summary><c>Interval.bind_processor</c> (<c>sql/sqltypes.py</c> lines 2368-2398): the datetime that long after 1970-01-01.</summary>
    [TestMethod]
    [DataRow(0L, 15240L, 0L, "1970-01-01 04:14:00.000000")]
    [DataRow(1L, 0L, 5L, "1970-01-02 00:00:00.000005")]
    [DataRow(0L, -1L, 0L, "1969-12-31 23:59:59.000000")]
    [DataRow(-719162L, 0L, 0L, "0001-01-01 00:00:00.000000")]
    [DataRow(2932896L, 86399L, 999999L, "9999-12-31 23:59:59.999999")]
    public void Bind_TimeDelta_IsTheDateTimeAfterTheEpoch(long days, long seconds, long microseconds, string expected)
    {
        Assert.AreEqual(expected, AgateSqlValueBinder.Bind(new PythonTimeDelta(days, seconds, microseconds)).Text);
    }

    /// <summary>CPython 3.14.0 <c>Modules/_datetimemodule.c</c> line 816, a day past either end and at the largest timedelta.</summary>
    [TestMethod]
    [DataRow(-719163L)]
    [DataRow(2932897L)]
    [DataRow(999999999L)]
    public void Bind_TimeDeltaPastTheCalendar_IsOverflowError(long days)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSqlValueBinder.Bind(new PythonTimeDelta(days, 0, 0)));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("date value out of range", error.Message);
    }

    /// <summary>Text is given as it is.</summary>
    [TestMethod]
    public void Bind_Text_IsUnchanged()
    {
        SqlValue value = AgateSqlValueBinder.Bind(" 012 \U0001F44D");

        Assert.AreEqual(" 012 \U0001F44D", value.Text);
    }
}
