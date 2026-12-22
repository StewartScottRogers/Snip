using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Pins CPython 3.14.0's <c>repr()</c> of the values agate-sql hands SQLAlchemy, before and after its bind processors.</summary>
[TestClass]
public sealed class AgateSqlValueReprTests
{
    private static readonly DateTime Noon = new(2020, 1, 2, 12, 0, 0, DateTimeKind.Unspecified);

    [TestMethod]
    public void Of_EachAgateType_IsItsPythonConstructor()
    {
        object?[] values = [null, true, false, PythonDecimal.Parse("1.50"), "it's", new PythonDate(new DateOnly(2020, 1, 2))];

        string row = AgateSqlValueRepr.OfRow(["n", "t", "f", "d", "s", "a"], values);

        Assert.AreEqual("""{'n': None, 't': True, 'f': False, 'd': Decimal('1.50'), 's': "it's", 'a': datetime.date(2020, 1, 2)}""", row, "Modules/_datetimemodule.c, date_repr.");
    }

    [TestMethod]
    [DataRow(0, 0, 0, "datetime.timedelta(0)")]
    [DataRow(2932897, 0, 0, "datetime.timedelta(days=2932897)")]
    [DataRow(-1, 5, 7, "datetime.timedelta(days=-1, seconds=5, microseconds=7)")]
    public void Of_TimeDelta_ShowsTheFieldsThatAreNotZero(int days, int seconds, int microseconds, string expected)
    {
        string text = AgateSqlValueRepr.Of(new PythonTimeDelta(days, seconds, microseconds));

        Assert.AreEqual(expected, text, "Modules/_datetimemodule.c, delta_repr.");
    }

    [TestMethod]
    [DataRow(0, 0, null, "datetime.datetime(2020, 1, 2, 12, 0)")]
    [DataRow(5, 0, null, "datetime.datetime(2020, 1, 2, 12, 0, 5)")]
    [DataRow(0, 1002, null, "datetime.datetime(2020, 1, 2, 12, 0, 0, 1002)")]
    [DataRow(0, 0, 0, "datetime.datetime(2020, 1, 2, 12, 0, tzinfo=datetime.timezone.utc)")]
    [DataRow(0, 0, -60, "datetime.datetime(2020, 1, 2, 12, 0, tzinfo=datetime.timezone(datetime.timedelta(days=-1, seconds=82800)))")]
    public void Of_DateTime_ShowsSecondsMicrosecondsAndZoneWhenThereAreAny(int seconds, int microseconds, int? offsetMinutes, string expected)
    {
        TimeSpan? offset = offsetMinutes is int minutes ? TimeSpan.FromMinutes(minutes) : null;

        string text = AgateSqlValueRepr.Of(new PythonDateTime(Noon.AddSeconds(seconds).AddMicroseconds(microseconds), offset));

        Assert.AreEqual(expected, text, "Modules/_datetimemodule.c, datetime_repr and timezone_repr.");
    }

    [TestMethod]
    public void OfBound_EachStorageClass_IsWhatTheBindProcessorReturns()
    {
        object?[] values = [null, true, PythonDecimal.Parse("40"), PythonDecimal.Parse("NaN"), "a\nb", new PythonDate(new DateOnly(2020, 1, 2))];

        string[] texts = [.. values.Select(AgateSqlValueRepr.OfBound)];

        CollectionAssert.AreEqual(new[] { "None", "1", "40.0", "nan", @"'a\nb'", "'2020-01-02'" }, texts, "engine/_processors_cy.py, to_float; sql/sqltypes.py, Boolean.bind_processor.");
    }
}
