using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Geo;

/// <summary>
/// csvjson's <c>GeoJsonGenerator</c> (csvkit 2.2.0's csvjson.py lines 163-234): finds the <c>--lat</c>,
/// <c>--lon</c>, <c>--type</c>, <c>--geometry</c> and <c>-k</c> columns, then makes a GeoJSON <c>Feature</c> of each
/// row and a <c>FeatureCollection</c> of a table.
/// </summary>
internal sealed class GeoJsonGenerator
{
    private readonly ColumnNames columnNames;
    private readonly CsvjsonGeoOptions options;
    private readonly int latColumn;
    private readonly int lonColumn;
    private readonly int? typeColumn;
    private readonly int? geometryColumn;
    private readonly int? idColumn;

    /// <summary>
    /// Ports <c>__init__</c> (lines 164-185). <c>match_column_identifier</c> is passed <c>self.args.zero_based</c> as its
    /// offset, so a column number counts from 0 without <c>--zero</c> and from 1 with it.
    /// </summary>
    /// <param name="columnNames">The column names: the table's (a tuple) or the header row read when streaming (a list).</param>
    /// <param name="options">The geographic options.</param>
    /// <exception cref="ColumnIdentifierException">An option names no column.</exception>
    public GeoJsonGenerator(ColumnNames columnNames, CsvjsonGeoOptions options)
    {
        this.columnNames = columnNames;
        this.options = options;
        int offset = options.ZeroBased ? 1 : 0;
        latColumn = ColumnIdentifiers.Match(columnNames, options.Lat, offset);
        lonColumn = ColumnIdentifiers.Match(columnNames, options.Lon, offset);
        typeColumn = MatchWhenGiven(options.Type, offset);
        geometryColumn = MatchWhenGiven(options.Geometry, offset);
        idColumn = MatchWhenGiven(options.Key, offset);
    }

    /// <summary>
    /// Ports <c>generate_feature_collection</c> (lines 187-215): the type, the bounding box unless <c>--no-bbox</c>, the
    /// features, and the <c>--crs</c> name when given.
    /// </summary>
    /// <param name="rows">The table's rows.</param>
    /// <returns>The <c>FeatureCollection</c>.</returns>
    public PythonDict GenerateFeatureCollection(IEnumerable<IReadOnlyList<object?>> rows)
    {
        List<object?> features = [];
        GeoJsonBounds bounds = new();
        foreach (IReadOnlyList<object?> row in rows)
        {
            PythonDict feature = FeatureForRow(row);
            if (!options.NoBbox)
            {
                bounds.AddFeature(feature);
            }

            features.Add(feature);
        }

        PythonDict collection = new();
        collection.Set("type", "FeatureCollection");
        if (!options.NoBbox)
        {
            collection.Set("bbox", bounds.Bbox());
        }

        collection.Set("features", features);
        if (!string.IsNullOrEmpty(options.Crs))
        {
            PythonDict properties = new();
            properties.Set("name", options.Crs);
            PythonDict crs = new();
            crs.Set("type", "name");
            crs.Set("properties", properties);
            collection.Set("crs", crs);
        }

        return collection;
    }

    /// <summary>
    /// Ports <c>feature_for_row</c> (lines 217-234): every true cell but the type, latitude, longitude and geometry
    /// ones as a property under its column name, the <c>-k</c> cell (even a false one) as the <c>id</c>, then the geometry.
    /// </summary>
    /// <param name="row">The row's cells.</param>
    /// <returns>The <c>Feature</c>.</returns>
    /// <exception cref="PythonException">A cell past the header's width, or what <see cref="GeometryForRow"/> raises.</exception>
    public PythonDict FeatureForRow(IReadOnlyList<object?> row)
    {
        PythonDict properties = new();
        PythonDict feature = new();
        feature.Set("type", "Feature");
        feature.Set("properties", properties);
        for (int index = 0; index < row.Count; index++)
        {
            AddCell(feature, properties, index, row[index]);
        }

        feature.Set("geometry", GeometryForRow(row));
        return feature;
    }

    /// <summary>
    /// Ports <c>geometry_for_row</c> (lines 236-255): the <c>--geometry</c> cell read as JSON, or a <c>Point</c> at the
    /// longitude and latitude when both read as non-zero floats, or <c>None</c>.
    /// </summary>
    private object? GeometryForRow(IReadOnlyList<object?> row)
    {
        if (geometryColumn is int geometry)
        {
            return PythonJsonDecoder.Loads(Cell(row, geometry), floatsAsDecimals: false);
        }

        double lon;
        double lat;
        try
        {
            lon = PythonValues.ToFloat(Cell(row, lonColumn));
            lat = PythonValues.ToFloat(Cell(row, latColumn));
        }
        catch (PythonException error) when (error.TypeName == "ValueError")
        {
            return null;
        }

        if (lon == 0 || lat == 0)
        {
            return null;
        }

        PythonDict point = new();
        point.Set("type", "Point");
        point.Set("coordinates", new List<object?> { lon, lat });
        return point;
    }

    /// <summary>One cell of <c>feature_for_row</c>: skipped when <c>None</c> or a geometry column, else the id or a true property.</summary>
    private void AddCell(PythonDict feature, PythonDict properties, int index, object? cell)
    {
        if (cell is null || IsGeometryColumn(index))
        {
            return;
        }

        if (IsColumn(idColumn, index))
        {
            feature.Set("id", cell);
        }
        else if (PythonValues.IsTrue(cell))
        {
            properties.Set(index < columnNames.Count ? columnNames.Names[index] : throw ListIndexOutOfRange(), cell);
        }
    }

    /// <summary>Whether the column is one of <c>--type</c>, <c>--lat</c>, <c>--lon</c> and <c>--geometry</c>, which are no properties.</summary>
    private bool IsGeometryColumn(int index) =>
        index == latColumn || index == lonColumn || IsColumn(typeColumn, index) || IsColumn(geometryColumn, index);

    private static bool IsColumn(int? column, int index) => column == index;

    private static object? Cell(IReadOnlyList<object?> row, int index) => index < row.Count ? row[index] : throw ListIndexOutOfRange();

    private static PythonException ListIndexOutOfRange() => new("IndexError", "list index out of range");

    private int? MatchWhenGiven(string? identifier, int offset) =>
        string.IsNullOrEmpty(identifier) ? null : ColumnIdentifiers.Match(columnNames, identifier, offset);
}
