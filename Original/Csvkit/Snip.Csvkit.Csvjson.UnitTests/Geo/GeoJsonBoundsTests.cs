using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Csvjson.Geo;

namespace Snip.Csvkit.Csvjson.UnitTests.Geo;

/// <summary>
/// csvjson's <c>GeoJsonBounds</c> (csvkit 2.2.0's csvjson.py lines 257-289) over geometries <c>--geometry</c> reads,
/// each given as JSON text.
/// </summary>
[TestClass]
public sealed class GeoJsonBoundsTests
{
    [TestMethod]
    [DataRow(new[] { "{\"type\": \"Point\", \"coordinates\": [3, 4]}" }, "[3, 4, 3, 4]", DisplayName = "A point")]
    [DataRow(new[] { "{\"coordinates\": [[1, 5.5], [-2, 2, 9]]}", "{\"coordinates\": [0.5, 7]}" }, "[-2, 2, 1, 7]", DisplayName = "A line walked point by point, then a point")]
    [DataRow(new[] { "{\"coordinates\": [[[1, 2]], [[3, 4]]]}" }, "[1, 2, 3, 4]", DisplayName = "Nested rings")]
    [DataRow(new[] { "{\"type\": \"Point\"}" }, "[null, null, null, null]", DisplayName = "No coordinates key: nothing is added")]
    [DataRow(new[] { "[\"x\"]", "\"no\"" }, "[null, null, null, null]", DisplayName = "A list or string without 'coordinates' adds nothing")]
    [DataRow(new[] { "{\"coordinates\": [1, null]}", "{\"coordinates\": [2, 3]}" }, "[1, 3, 2, 3]", DisplayName = "A None latitude is replaced by the next")]
    [DataRow(new[] { "{\"coordinates\": [true, 2]}" }, "[true, 2, true, 2]", DisplayName = "A bool is an int to isinstance")]
    public void AddFeature_Geometries_GivesTheirBoundingBox(string[] geometries, string expected)
    {
        GeoJsonBounds bounds = new();

        foreach (string geometry in geometries)
        {
            bounds.AddFeature(Feature(geometry));
        }

        Assert.AreEqual(expected, Encode(bounds.Bbox()));
    }

    [TestMethod]
    [DataRow("5", "TypeError", "argument of type 'int' is not a container or iterable", DisplayName = "'coordinates' in an int")]
    [DataRow("[\"coordinates\"]", "TypeError", "list indices must be integers or slices, not str", DisplayName = "A list holding 'coordinates' is indexed by a string")]
    [DataRow("\"coordinates\"", "TypeError", "string indices must be integers, not 'str'", DisplayName = "A string holding 'coordinates' is indexed by a string")]
    [DataRow("{\"coordinates\": []}", "IndexError", "list index out of range", DisplayName = "No coordinates")]
    [DataRow("{\"coordinates\": [1]}", "IndexError", "list index out of range", DisplayName = "A longitude without a latitude")]
    [DataRow("{\"coordinates\": [1, 2, 3, 4]}", "TypeError", "object of type 'int' has no len()", DisplayName = "Four numbers are walked one by one")]
    [DataRow("{\"coordinates\": \"\"}", "IndexError", "string index out of range", DisplayName = "An empty string")]
    [DataRow("{\"coordinates\": \"ab\"}", "RecursionError", "maximum recursion depth exceeded", DisplayName = "A string's characters are strings without end")]
    [DataRow("{\"coordinates\": {\"a\": 1}}", "KeyError", "0", DisplayName = "A small dict has no key 0")]
    [DataRow("{\"coordinates\": {\"\": 1, \"b\": 2, \"c\": 3, \"d\": 4}}", "IndexError", "string index out of range", DisplayName = "A larger dict is walked by its keys")]
    public void AddFeature_BadCoordinates_RaisesWhatPythonRaises(string geometry, string typeName, string message)
    {
        GeoJsonBounds bounds = new();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => bounds.AddFeature(Feature(geometry)));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void AddFeature_StringLatitudeThenNumber_RaisesTypeError()
    {
        GeoJsonBounds bounds = new();
        bounds.AddFeature(Feature("{\"coordinates\": [1, \"a\"]}"));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => bounds.AddFeature(Feature("{\"coordinates\": [2, 3]}")));

        Assert.AreEqual("'<' not supported between instances of 'int' and 'str'", error.Message);
        Assert.AreEqual(BigInteger.One, bounds.Bbox()[0]);
    }

    private static PythonDict Feature(string geometry)
    {
        PythonDict feature = new();
        feature.Set("geometry", PythonJsonDecoder.Loads(geometry, floatsAsDecimals: false));
        return feature;
    }

    private static string Encode(object? value)
    {
        using StringWriter output = new();
        new PythonJsonEncoder(output, indent: null, ensureAscii: false, defaultValue: null).Dump(value);
        return output.ToString();
    }
}
