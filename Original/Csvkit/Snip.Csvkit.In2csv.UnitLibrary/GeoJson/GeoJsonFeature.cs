using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.GeoJson;

/// <summary>
/// One feature as <c>geojson2csv</c> parses it (<c>csvkit/convert/geojs.py</c> lines 35-52): its <c>id</c>, its
/// properties, its geometry as JSON, the geometry's type, and a <c>Point</c>'s first two coordinates.
/// </summary>
internal sealed class GeoJsonFeature
{
    private readonly object? id;
    private readonly PythonJsonObject properties;
    private readonly string geometry;
    private readonly object? geometryType;
    private readonly object? longitude;
    private readonly object? latitude;

    private GeoJsonFeature(object? id, PythonJsonObject properties, string geometry, object? geometryType, (object? Longitude, object? Latitude) point)
    {
        this.id = id;
        this.properties = properties;
        this.geometry = geometry;
        this.geometryType = geometryType;
        (longitude, latitude) = point;
    }

    /// <summary>Parses one feature, adding its new property names to <paramref name="propertyFields"/>.</summary>
    /// <param name="feature">The feature.</param>
    /// <param name="propertyFields">The property names seen so far, in order.</param>
    /// <returns>The parsed feature.</returns>
    /// <exception cref="PythonException">The feature is not an object, its properties are not one, or it has no <c>geometry</c>.</exception>
    public static GeoJsonFeature Parse(object? feature, List<string> propertyFields)
    {
        PythonJsonObject featureObject = feature as PythonJsonObject ?? throw NoAttribute(feature, "get");
        PythonJsonObject properties = PropertiesOf(featureObject);
        propertyFields.AddRange(properties.Keys.Where(name => !propertyFields.Contains(name, StringComparer.Ordinal)).ToList());
        object? geometry = featureObject.ContainsKey("geometry")
            ? featureObject.Get("geometry")
            : throw new PythonException("KeyError", PythonStrings.Repr("geometry"));
        object? geometryType = GeometryType(geometry);
        return new GeoJsonFeature(featureObject.Get("id"), properties, PythonJsonEncoder.Dumps(geometry), geometryType, PointOf(geometry, geometryType));
    }

    /// <summary>Line 36: <c>feature.get('properties', {})</c>, which must have <c>keys</c>.</summary>
    private static PythonJsonObject PropertiesOf(PythonJsonObject feature)
    {
        object? properties = feature.ContainsKey("properties") ? feature.Get("properties") : new PythonJsonObject();
        return properties as PythonJsonObject ?? throw NoAttribute(properties, "keys");
    }

    /// <summary>Lines 46-49: a <c>Point</c> with <c>coordinates</c> gives its first two, anything else None and None.</summary>
    private static (object? Longitude, object? Latitude) PointOf(object? geometry, object? geometryType) =>
        geometryType is "Point" && ((PythonJsonObject)geometry!).ContainsKey("coordinates")
            ? FirstTwo(((PythonJsonObject)geometry).Get("coordinates"))
            : (null, null);

    /// <summary>Lines 64-75: the row, each property's value as it is but an object as JSON.</summary>
    /// <param name="propertyFields">Every property name, in order.</param>
    /// <returns>The row's fields, as the CSV writer is given them.</returns>
    public IEnumerable<object?> Row(IReadOnlyList<string> propertyFields)
    {
        List<object?> row = [Field(id)];
        foreach (string field in propertyFields)
        {
            object? value = properties.Get(field);
            row.Add(value is PythonJsonObject ? PythonJsonEncoder.Dumps(value) : Field(value));
        }

        row.AddRange([geometry, Field(geometryType), Field(longitude), Field(latitude)]);
        return row;
    }

    /// <summary>A value as the CSV writer writes it: None as None, anything else as its <c>str()</c>.</summary>
    private static string? Field(object? value) => value is null ? null : PythonValues.Str(value);

    /// <summary>Lines 41-45: a true geometry's <c>get('type')</c>, else None.</summary>
    private static object? GeometryType(object? geometry)
    {
        if (!PythonValues.IsTrue(geometry))
        {
            return null;
        }

        PythonJsonObject geometryObject = geometry as PythonJsonObject ?? throw NoAttribute(geometry, "get");
        return geometryObject.Get("type");
    }

    /// <summary>Line 47: <c>longitude, latitude = geometry['coordinates'][0:2]</c>.</summary>
    private static (object? Longitude, object? Latitude) FirstTwo(object? coordinates)
    {
        List<object?> items = coordinates switch
        {
            List<object?> list => [.. list.Take(2)],
            string text => [.. text.Take(2).Select(character => (object?)character.ToString())],
            PythonJsonObject => throw new PythonException("KeyError", "slice(0, 2, None)"),
            _ => throw new PythonException("TypeError", $"'{PythonValues.TypeName(coordinates)}' object is not subscriptable"),
        };
        return items.Count == 2
            ? (items[0], items[1])
            : throw new PythonException("ValueError", $"not enough values to unpack (expected 2, got {items.Count})");
    }

    private static PythonException NoAttribute(object? value, string attribute) =>
        new("AttributeError", $"'{PythonValues.TypeName(value)}' object has no attribute '{attribute}'");
}
