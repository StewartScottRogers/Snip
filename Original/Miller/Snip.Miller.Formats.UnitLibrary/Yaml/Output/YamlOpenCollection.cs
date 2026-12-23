using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>A map or an array that <see cref="YamlEmitter"/> is writing.</summary>
/// <param name="Children">The fields or elements still to write; an element has no key.</param>
/// <param name="Indent">The column its keys or items start at.</param>
/// <param name="IsEmpty">Whether it holds nothing.</param>
internal sealed record YamlOpenCollection(IEnumerator<KeyValuePair<string?, MillerValue>> Children, int Indent, bool IsEmpty)
{
    /// <summary>Opens a value at its first child.</summary>
    /// <param name="value">The value.</param>
    /// <param name="indent">The column its keys or items start at.</param>
    /// <returns>The open collection, or <see langword="null"/> when the value is neither a map nor an array.</returns>
    public static YamlOpenCollection? Of(MillerValue value, int indent) => value.Kind switch
    {
        MillerValueKind.Map => new YamlOpenCollection(FieldsOf(value.MapValue).GetEnumerator(), indent, value.MapValue.Count == 0),
        MillerValueKind.Array => new YamlOpenCollection(ElementsOf(value.ArrayValue).GetEnumerator(), indent, value.ArrayValue.Count == 0),
        _ => null,
    };

    private static IEnumerable<KeyValuePair<string?, MillerValue>> FieldsOf(MillerMap map) =>
        map.Select(field => KeyValuePair.Create<string?, MillerValue>(field.Key, field.Value));

    private static IEnumerable<KeyValuePair<string?, MillerValue>> ElementsOf(IReadOnlyList<MillerValue> elements) =>
        elements.Select(element => KeyValuePair.Create<string?, MillerValue>(null, element));
}
