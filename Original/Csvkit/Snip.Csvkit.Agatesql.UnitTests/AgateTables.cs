using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agatesql;

/// <summary>Agate tables the tests compile, built from already cast values as <c>agate.Table</c> holds them.</summary>
internal static class AgateTables
{
    /// <summary>Builds a table from names, types and rows of cast values.</summary>
    public static AgateTable Create(string[] names, AgateDataType[] types, params object?[][] rows) =>
        new(names, types, [.. rows.Select(row => (IReadOnlyList<object?>)row)]);

    /// <summary>A decimal as agate's <c>Number</c> casts it.</summary>
    public static PythonDecimal Number(string text) => PythonDecimal.Parse(text);

    /// <summary>
    /// csvkit 2.2.0's <c>examples/testfixed_converted.csv</c> as csvsql reads it with type inference: text, date,
    /// integer, boolean, float, time (a TimeDelta), datetime and an empty column (Boolean, every value None), the last
    /// row blank but for its text.
    /// </summary>
    public static AgateTable TestfixedConverted() => Create(
        ["text", "date", "integer", "boolean", "float", "time", "datetime", "empty_column"],
        [new AgateText(), new AgateDate(), new AgateNumber(), new AgateBoolean(), new AgateNumber(), new AgateTimeDelta(), new AgateDateTime(), new AgateBoolean()],
        ["Chicago Reader", new PythonDate(new DateOnly(1971, 1, 1)), Number("40"), true, Number("1.0"), new PythonTimeDelta(0, 15240, 0), new PythonDateTime(new DateTime(1971, 1, 1, 4, 14, 0), null), null],
        ["Chicago Sun-Times", new PythonDate(new DateOnly(1948, 1, 1)), Number("63"), true, Number("1.24"), new PythonTimeDelta(0, 53833, 0), new PythonDateTime(new DateTime(1948, 1, 1, 14, 57, 13), null), null],
        ["Chicago Tribune", new PythonDate(new DateOnly(1920, 1, 1)), Number("164"), false, Number("41800000.01"), new PythonTimeDelta(0, 0, 0), new PythonDateTime(new DateTime(1920, 1, 1, 0, 0, 0), null), null],
        ["Row with blanks", null, null, null, null, null, null, null]);

    /// <summary>
    /// agate-sql 0.7.3's <c>tests/test_agatesql.py</c> <c>setUp</c> table (lines 14-30): number, textcol, boolean, date
    /// and datetime, the last row None but for its text.
    /// </summary>
    public static AgateTable AgateSqlTestTable() => Create(
        ["number", "textcol", "boolean", "date", "datetime"],
        [new AgateNumber(), new AgateText(), new AgateBoolean(), new AgateDate(), new AgateDateTime()],
        [Number("1.123"), "a", true, new PythonDate(new DateOnly(2015, 11, 4)), new PythonDateTime(new DateTime(2015, 11, 4, 12, 22, 0), null)],
        [Number("2"), "\U0001F44D", false, new PythonDate(new DateOnly(2015, 11, 5)), new PythonDateTime(new DateTime(2015, 11, 4, 12, 45, 0), null)],
        [Number("2"), "c", false, new PythonDate(new DateOnly(2015, 11, 5)), new PythonDateTime(new DateTime(2015, 11, 4, 12, 45, 0), null)],
        [null, "b", null, null, null]);
}
