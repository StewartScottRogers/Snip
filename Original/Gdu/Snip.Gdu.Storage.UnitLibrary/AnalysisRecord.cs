using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Snip.Gdu.Storage;

/// <summary>What gdu's database records about the analysis it holds, as JSON under the metadata key <c>analysis</c>.</summary>
/// <param name="Root">The scanned root's absolute path.</param>
/// <param name="State">How far the scan got.</param>
internal sealed record AnalysisRecord(string Root, string State)
{
    /// <summary>The version of the SQLite database's layout; a badger database's records have their own. A database of another version has to be scanned again.</summary>
    public const long Format = 1;

    /// <summary>The state while the scan runs, which stays when it never finishes.</summary>
    public const string Unfinished = "unfinished";

    /// <summary>The state once everything is stored.</summary>
    public const string Complete = "complete";

    /// <summary>The state gdu records for a scan its user stopped, which it still shows.</summary>
    public const string Stopped = "stopped";

    private static readonly JsonWriterOptions PlainText = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Reads a record.</summary>
    /// <param name="json">The JSON.</param>
    /// <param name="format">The version the database has to be of.</param>
    /// <returns>The record, or <see langword="null"/> when another version of gdu wrote it.</returns>
    public static AnalysisRecord? Parse(string json, long format = Format)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("format").GetInt64() == format
                ? new AnalysisRecord(document.RootElement.GetProperty("root").GetString()!, document.RootElement.GetProperty("state").GetString()!)
                : null;
        }
        catch (Exception failure) when (failure is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Writes the record as gdu does.</summary>
    /// <param name="format">The version of the database it is written into.</param>
    public string ToJson(long format = Format)
    {
        using MemoryStream json = new();
        using (Utf8JsonWriter writer = new(json, PlainText))
        {
            writer.WriteStartObject();
            writer.WriteNumber("format", format);
            writer.WriteString("root", Root);
            writer.WriteString("state", State);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(json.ToArray());
    }
}
