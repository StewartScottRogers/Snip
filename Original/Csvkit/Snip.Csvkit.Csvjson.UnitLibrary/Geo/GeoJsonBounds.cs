using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Geo;

/// <summary>
/// csvjson's <c>GeoJsonBounds</c> (csvkit 2.2.0's csvjson.py lines 257-289): the bounding box of every coordinate
/// in the features' geometries, compared with Python's operators, so a geometry <c>--geometry</c> read that is not
/// coordinates fails as it does in Python.
/// </summary>
internal sealed class GeoJsonBounds
{
    private object? minLon;
    private object? minLat;
    private object? maxLon;
    private object? maxLat;

    /// <summary><c>bbox</c>: <c>[min_lon, min_lat, max_lon, max_lat]</c>, <c>None</c> where nothing was added.</summary>
    /// <returns>The box.</returns>
    public List<object?> Bbox() => [minLon, minLat, maxLon, maxLat];

    /// <summary>
    /// <c>add_feature</c>: when the feature's geometry holds <c>coordinates</c> (<c>'coordinates' in geometry</c>:
    /// a dict's key, a list's item, a string's substring), adds them.
    /// </summary>
    /// <param name="feature">The feature.</param>
    /// <exception cref="PythonException">The <c>TypeError</c>, <c>IndexError</c>, <c>KeyError</c> or <c>RecursionError</c> Python raises.</exception>
    public void AddFeature(PythonDict feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        object? geometry = feature.Get("geometry");
        if (Contains(geometry, "coordinates"))
        {
            UpdateCoordinates(Subscript(geometry));
        }
    }

    private static bool Contains(object? container, string item) => container switch
    {
        PythonDict dict => dict.ContainsKey(item),
        List<object?> list => list.Any(element => PythonComparison.AreEqual(element, item)),
        string text => text.Contains(item, StringComparison.Ordinal),
        _ => throw new PythonException("TypeError", $"argument of type '{PythonTypeNames.TypeName(container)}' is not a container or iterable"),
    };

    /// <summary><c>geometry['coordinates']</c> of a geometry that holds it.</summary>
    private static object? Subscript(object? geometry) => geometry switch
    {
        PythonDict dict => dict.Get("coordinates"),
        List<object?> => throw new PythonException("TypeError", "list indices must be integers or slices, not str"),
        _ => throw new PythonException("TypeError", "string indices must be integers, not 'str'"),
    };

    /// <summary>
    /// <c>update_coordinates</c>: a sequence of at most three whose first item is a number is a position
    /// (longitude, latitude); any other is walked item by item. A non-empty string never ends that walk, each
    /// character being a string again, so Python runs out of recursion.
    /// </summary>
    private void UpdateCoordinates(object? coordinates)
    {
        switch (coordinates)
        {
            case List<object?> list:
                UpdateList(list);
                break;
            case string text:
                throw StringFailure(text);
            case PythonDict dict:
                throw DictFailure(dict);
            default:
                throw new PythonException("TypeError", $"object of type '{PythonTypeNames.TypeName(coordinates)}' has no len()");
        }
    }

    private void UpdateList(List<object?> list)
    {
        if (IsPosition(list))
        {
            UpdateLon(list[0]);
            UpdateLat(list.Count > 1 ? list[1] : throw ListIndexOutOfRange());
            return;
        }

        foreach (object? coordinate in list)
        {
            UpdateCoordinates(coordinate);
        }
    }

    /// <summary><c>len(coordinates) &lt;= 3 and isinstance(coordinates[0], (float, int))</c>.</summary>
    private static bool IsPosition(List<object?> list) =>
        list.Count <= 3 && IsNumber(list.Count > 0 ? list[0] : throw ListIndexOutOfRange());

    private static bool IsNumber(object? value) => value is bool or BigInteger or double;

    private static PythonException ListIndexOutOfRange() => new("IndexError", "list index out of range");

    /// <summary>A non-empty string's characters are strings again, so the walk never ends.</summary>
    private static PythonException StringFailure(string text) => text.Length == 0
        ? new PythonException("IndexError", "string index out of range")
        : new PythonException("RecursionError", "maximum recursion depth exceeded");

    /// <summary>
    /// A dict of at most three keys fails at <c>coordinates[0]</c>; a larger one is walked by its keys, strings
    /// that <c>json.loads</c> made, so it fails as its first key does.
    /// </summary>
    private static PythonException DictFailure(PythonDict dict) =>
        dict.Count <= 3 ? new PythonException("KeyError", "0") : StringFailure((string)dict.Keys[0]!);

    private void UpdateLat(object? lat)
    {
        if (minLat is null || PythonComparison.Less(lat, minLat))
        {
            minLat = lat;
        }

        if (maxLat is null || PythonComparison.Greater(lat, maxLat))
        {
            maxLat = lat;
        }
    }

    private void UpdateLon(object? lon)
    {
        if (minLon is null || PythonComparison.Less(lon, minLon))
        {
            minLon = lon;
        }

        if (maxLon is null || PythonComparison.Greater(lon, maxLon))
        {
            maxLon = lon;
        }
    }
}
