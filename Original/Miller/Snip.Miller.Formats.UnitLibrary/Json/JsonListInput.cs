namespace Snip.Miller.Formats.Json;

/// <summary>
/// Whether the JSON input held a top-level array: the JSON reader marks it, and the JSON writer reads it at the end
/// of a stream with no records, where mlr 6.24.0 writes <c>[</c> and <c>]</c> only when the input had a list.
/// </summary>
public sealed class JsonListInput
{
    /// <summary>Gets a value indicating whether the reader has met a top-level array.</summary>
    public bool WasSeen { get; private set; }

    /// <summary>Records that the reader met a top-level array.</summary>
    internal void MarkSeen() => this.WasSeen = true;
}
