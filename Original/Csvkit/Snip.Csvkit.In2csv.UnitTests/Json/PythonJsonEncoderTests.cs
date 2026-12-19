using System.Numerics;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.UnitTests.Json;

/// <summary><c>json.dumps</c> with its defaults, pinned from CPython 3.14's <c>Lib/json/encoder.py</c>.</summary>
[TestClass]
public sealed class PythonJsonEncoderTests
{
    [TestMethod]
    public void Dumps_EveryValue_WritesPythonsDefaults()
    {
        PythonJsonObject value = new();
        value.Set("n", null);
        value.Set("t", true);
        value.Set("f", false);
        value.Set("i", new BigInteger(-3));
        value.Set("x", 1e16);
        value.Set("nan", double.NaN);
        value.Set("inf", double.PositiveInfinity);
        value.Set("ninf", double.NegativeInfinity);
        value.Set("s", "q\"\\\n\r\t\b\f\u0001\u007F\u00E9\U0001F600~");
        value.Set("l", new List<object?> { new BigInteger(1), new List<object?>(), new PythonJsonObject() });

        Assert.AreEqual(
            "{\"n\": null, \"t\": true, \"f\": false, \"i\": -3, \"x\": 1e+16, \"nan\": NaN, \"inf\": Infinity, \"ninf\": -Infinity, "
            + "\"s\": \"q\\\"\\\\\\n\\r\\t\\b\\f\\u0001\\u007f\\u00e9\\ud83d\\ude00~\", \"l\": [1, [], {}]}",
            PythonJsonEncoder.Dumps(value));
    }
}
