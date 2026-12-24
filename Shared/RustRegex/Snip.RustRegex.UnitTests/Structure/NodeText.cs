namespace Snip.RustRegex.Structure;

/// <summary>Writes a part of a pattern as text for the tests: texts in quotes, sets as their ranges in hexadecimal.</summary>
internal static class NodeText
{
    private const int MostRangesShown = 4;

    public static string Of(RustNode node) => node switch
    {
        RustNothing => "nothing",
        RustLiteral literal => $"'{literal.Text}'",
        RustClass one => (one.IsBytes ? "bytes" : string.Empty) + Of(one.Set),
        RustAssertion assertion => assertion.IsMultiline ? assertion.Text + "m" : assertion.Text,
        RustCapture => $"({Of(node.Parts[0])})",
        RustRepetition repetition => $"{Of(node.Parts[0])}{{{repetition.Minimum},{repetition.Maximum}}}",
        RustConcatenation => $"<{string.Join(' ', node.Parts.Select(Of))}>",
        _ => $"<{string.Join('|', node.Parts.Select(Of))}>",
    };

    public static string Of(CharacterSet set) => set.Ranges.Count > MostRangesShown
        ? $"[{set.Ranges.Count} ranges]"
        : $"[{string.Join(' ', set.Ranges.Select(range => range.First == range.Last ? $"{range.First:X}" : $"{range.First:X}-{range.Last:X}"))}]";
}
