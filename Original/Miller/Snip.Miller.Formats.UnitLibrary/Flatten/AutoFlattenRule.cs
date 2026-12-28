namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Tells when mlr 6.24.0 flattens or unflattens records at the end of the chain: it flattens for
/// any output but JSON, JSON Lines, YAML and DCF (whose writer puts a map as JSON), and unflattens
/// for JSON, JSON Lines and YAML output only, when the input is none of those.
/// </summary>
public static class AutoFlattenRule
{
    /// <summary>Tells whether records are flattened before they are written.</summary>
    /// <param name="outputFormat">The output format's name, as mlr's <c>--o*</c> flags set it (<c>dkvp</c>, <c>json</c>, <c>jsonl</c> …).</param>
    /// <param name="autoFlatten"><see langword="false"/> under <c>--no-auto-flatten</c>.</param>
    /// <returns><see langword="true"/> when <see cref="RecordFlattener"/> applies.</returns>
    public static bool Flattens(string outputFormat, bool autoFlatten) => autoFlatten && outputFormat != "dcf" && !IsJsonLike(outputFormat);

    /// <summary>Tells whether records are unflattened before they are written.</summary>
    /// <param name="inputFormat">The input format's name, as mlr's <c>--i*</c> flags set it (<c>--ijsonl</c> sets <c>json</c>).</param>
    /// <param name="outputFormat">The output format's name.</param>
    /// <param name="autoUnflatten"><see langword="false"/> under <c>--no-auto-unflatten</c>.</param>
    /// <returns><see langword="true"/> when <see cref="RecordUnflattener"/> applies.</returns>
    public static bool Unflattens(string inputFormat, string outputFormat, bool autoUnflatten) =>
        autoUnflatten && IsJsonLike(outputFormat) && !IsJsonLike(inputFormat);

    private static bool IsJsonLike(string format) => format is "json" or "jsonl" or "yaml";
}
