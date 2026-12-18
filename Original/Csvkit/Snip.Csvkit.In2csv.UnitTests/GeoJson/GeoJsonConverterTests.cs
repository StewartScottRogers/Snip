using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.GeoJson;

namespace Snip.Csvkit.In2csv.UnitTests.GeoJson;

/// <summary>csvkit 2.2.0's <c>geojson2csv</c>, pinned from <c>csvkit/convert/geojs.py</c> and CPython 3.14's messages.</summary>
[TestClass]
public sealed class GeoJsonConverterTests
{
    private const string Header = "id,geojson,type,longitude,latitude\n";

    [TestMethod]
    [DataRow("{}", "TypeError", "JSON document is not valid GeoJSON: No top-level \"type\" key.", DisplayName = "No type (lines 21-22)")]
    [DataRow("{\"type\": \"Feature\"}", "TypeError", "Only GeoJSON with root FeatureCollection type is supported. Not Feature", DisplayName = "Another type (lines 24-25)")]
    [DataRow("{\"type\": 5}", "TypeError", "Only GeoJSON with root FeatureCollection type is supported. Not 5", DisplayName = "A type that is not a string")]
    [DataRow("{\"type\": \"FeatureCollection\"}", "TypeError", "JSON document is not a valid FeatureCollection: No top-level \"features\" key.", DisplayName = "No features (lines 27-28)")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": 5}", "TypeError", "'int' object is not iterable", DisplayName = "Features not iterable")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": {\"a\": 1}}", "AttributeError", "'str' object has no attribute 'get'", DisplayName = "Features an object: its keys are features")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": \"ab\"}", "AttributeError", "'str' object has no attribute 'get'", DisplayName = "Features a string: its characters are features")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"properties\": null}]}", "AttributeError", "'NoneType' object has no attribute 'keys'", DisplayName = "Null properties")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{}]}", "KeyError", "'geometry'", DisplayName = "No geometry (line 40)")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"geometry\": [1]}]}", "AttributeError", "'list' object has no attribute 'get'", DisplayName = "A geometry that is not an object")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"geometry\": {\"type\": \"Point\", \"coordinates\": [1]}}]}", "ValueError", "not enough values to unpack (expected 2, got 1)", DisplayName = "One coordinate (line 47)")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"geometry\": {\"type\": \"Point\", \"coordinates\": {}}}]}", "KeyError", "slice(0, 2, None)", DisplayName = "Coordinates an object")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"geometry\": {\"type\": \"Point\", \"coordinates\": 5}}]}", "TypeError", "'int' object is not subscriptable", DisplayName = "Coordinates a number")]
    public void Convert_NotAFeatureCollectionCsvkitReads_Raises(string document, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => GeoJsonConverter.Convert(document));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": []}", Header, DisplayName = "No features: the header alone")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"id\": \"f\", \"geometry\": {}}]}", Header + "f,{},,,\n", DisplayName = "A false geometry has no type")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"id\": 1.5, \"geometry\": {\"type\": \"Point\"}}]}", Header + "1.5,\"{\"\"type\"\": \"\"Point\"\"}\",Point,,\n", DisplayName = "A Point without coordinates")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"geometry\": {\"type\": \"Point\", \"coordinates\": \"xy\"}}]}", Header + ",\"{\"\"type\"\": \"\"Point\"\", \"\"coordinates\"\": \"\"xy\"\"}\",Point,x,y\n", DisplayName = "String coordinates slice to characters")]
    [DataRow("{\"type\": \"FeatureCollection\", \"features\": [{\"properties\": {\"b\": true, \"n\": 1e16}, \"geometry\": null}]}", "id,b,n,geojson,type,longitude,latitude\n,True,1e+16,null,,,\n", DisplayName = "Property values written as str()")]
    public void Convert_FeatureCollection_WritesItsRows(string document, string expected)
    {
        Assert.AreEqual(expected, GeoJsonConverter.Convert(document));
    }
}
