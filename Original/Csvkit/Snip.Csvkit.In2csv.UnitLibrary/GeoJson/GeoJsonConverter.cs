using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.GeoJson;

/// <summary>
/// csvkit 2.2.0's <c>geojson2csv</c> (<c>csvkit/convert/geojs.py</c> lines 10-78): a <c>FeatureCollection</c>'s
/// features as rows of <c>id</c>, each property in the order first seen, the geometry as JSON, its type and a
/// point's longitude and latitude. The CSV is built whole and returned, so an error leaves no output.
/// </summary>
internal static class GeoJsonConverter
{
    /// <summary><c>geojson2csv(f)</c> over the document's text.</summary>
    /// <param name="document">The input's text.</param>
    /// <returns>The CSV.</returns>
    /// <exception cref="PythonException">The document is not JSON, or not a <c>FeatureCollection</c> csvkit reads.</exception>
    public static string Convert(string document)
    {
        PythonDict root = CheckFeatureCollection(PythonJsonDecoder.Loads(document, floatsAsDecimals: false));
        List<string> propertyFields = [];
        List<GeoJsonFeature> features = [];
        foreach (object? feature in IterateFeatures(root.Get("features")))
        {
            features.Add(GeoJsonFeature.Parse(feature, propertyFields));
        }

        using StringWriter output = new();
        AgateCsvWriter writer = new(output, new CsvDialectOptions());
        writer.WriteRow(["id", .. propertyFields, "geojson", "type", "longitude", "latitude"]);
        foreach (GeoJsonFeature feature in features)
        {
            writer.WriteRow(feature.Row(propertyFields));
        }

        return output.ToString();
    }

    /// <summary>Lines 16-28: the root must be an object whose <c>type</c> is <c>FeatureCollection</c> and which has <c>features</c>.</summary>
    private static PythonDict CheckFeatureCollection(object? document)
    {
        if (document is not PythonDict root)
        {
            throw new PythonException("TypeError", "JSON document is not valid GeoJSON: Root element is not an object.");
        }

        if (!root.ContainsKey("type"))
        {
            throw new PythonException("TypeError", "JSON document is not valid GeoJSON: No top-level \"type\" key.");
        }

        object? type = root.Get("type");
        if (type is not "FeatureCollection")
        {
            throw new PythonException("TypeError", $"Only GeoJSON with root FeatureCollection type is supported. Not {PythonValues.Str(type)}");
        }

        return root.ContainsKey("features")
            ? root
            : throw new PythonException("TypeError", "JSON document is not a valid FeatureCollection: No top-level \"features\" key.");
    }

    /// <summary><c>for feature in features</c>: a list's items, a dict's keys, a string's characters.</summary>
    private static IEnumerable<object?> IterateFeatures(object? features) => features switch
    {
        List<object?> items => items,
        PythonDict dictionary => dictionary.Keys,
        string text => text.Select(character => (object?)character.ToString()),
        _ => throw new PythonException("TypeError", $"'{PythonValues.TypeName(features)}' object is not iterable"),
    };
}
