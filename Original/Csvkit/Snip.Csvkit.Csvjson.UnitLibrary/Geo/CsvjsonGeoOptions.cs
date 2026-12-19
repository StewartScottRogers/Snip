namespace Snip.Csvkit.Csvjson.Geo;

/// <summary>The options csvjson's <c>GeoJsonGenerator</c> reads from <c>self.args</c> (csvjson.py lines 164-215).</summary>
/// <param name="Lat">The <c>--lat</c> column identifier.</param>
/// <param name="Lon">The <c>--lon</c> column identifier.</param>
/// <param name="Type">The <c>--type</c> column identifier, or <see langword="null"/>.</param>
/// <param name="Geometry">The <c>--geometry</c> column identifier, or <see langword="null"/>.</param>
/// <param name="Key">The <c>-k</c> column identifier, the feature's <c>id</c>, or <see langword="null"/>.</param>
/// <param name="Crs">The <c>--crs</c> name, or <see langword="null"/>.</param>
/// <param name="ZeroBased">Whether <c>--zero</c> was given.</param>
/// <param name="NoBbox">Whether <c>--no-bbox</c> was given.</param>
internal sealed record CsvjsonGeoOptions(string Lat, string Lon, string? Type, string? Geometry, string? Key, string? Crs, bool ZeroBased, bool NoBbox);
