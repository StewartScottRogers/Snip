using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Json;

namespace Snip.Csvkit.Csvjson.UnitTests.Json;

/// <summary><c>json.dump(..., ensure_ascii=False, default=default_str_decimal)</c>, pinned from csvkit 2.2.0's cli.py.</summary>
[TestClass]
public sealed class CsvkitJsonDefaultTests
{
    [TestMethod]
    public void Dump_AgateValues_WritesThemThroughDefaultStrDecimal()
    {
        List<object?> values =
        [
            PythonDecimal.Parse("1.50"),
            new PythonDate(new DateOnly(2026, 1, 2)),
            new PythonDateTime(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), null),
            false,
        ];
        using StringWriter output = new();

        new PythonJsonEncoder(output, indent: null, ensureAscii: false, CsvkitJsonDefault.StrDecimal).Dump(values);

        Assert.AreEqual("[\"1.50\", \"2026-01-02\", \"2026-01-02T03:04:05\", false]", output.ToString());
    }

    [TestMethod]
    public void Dump_TimeDeltaInAList_WritesWhatCameBeforeThenRaisesTypeError()
    {
        using StringWriter output = new();
        PythonJsonEncoder encoder = new(output, BigInteger.One, ensureAscii: false, CsvkitJsonDefault.StrDecimal);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => encoder.Dump(new List<object?> { "a", new PythonTimeDelta(0, 0, 0) }));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("datetime.timedelta(0) is not JSON serializable", error.Message);
        Assert.AreEqual("[\n \"a\",\n ", output.ToString());
    }
}
