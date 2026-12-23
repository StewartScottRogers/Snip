namespace Snip.Miller.Verbs.Values;

/// <summary>
/// mlr 6.24.0's <c>latin1-to-utf8</c> and <c>utf8-to-latin1</c> (<c>pkg/transformers/latin1_to_utf8.go</c> and
/// <c>utf8_to_latin1.go</c>): the DSL functions of those names applied to every string value. Field names, and despite the
/// usage the strings inside maps and arrays, stay as they are.
/// </summary>
/// <remarks>Snip's values are text, so a byte that is not UTF-8 is not read or written as mlr does (ADR-0115, BL-640).</remarks>
internal static class Latin1Verbs
{
    private const string Latin1ToUtf8Usage =
        "Usage: mlr latin1-to-utf8, with no options.\n" +
        "Recursively converts record strings from Latin-1 to UTF-8.\n" +
        "For field-level control, please see the latin1_to_utf8 DSL function.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    private const string Utf8ToLatin1Usage =
        "Usage: mlr utf8-to-latin1, with no options.\n" +
        "Recursively converts record strings from UTF-8 to Latin-1.\n" +
        "For field-level control, please see the utf8_to_latin1 DSL function.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<bool>> NoFlags = [];

    /// <summary>Gets the catalogue entry of <c>latin1-to-utf8</c>.</summary>
    public static VerbEntry Latin1ToUtf8 { get; } = Entry("latin1-to-utf8", "latin1_to_utf8", Latin1ToUtf8Usage);

    /// <summary>Gets the catalogue entry of <c>utf8-to-latin1</c>.</summary>
    public static VerbEntry Utf8ToLatin1 { get; } = Entry("utf8-to-latin1", "utf8_to_latin1", Utf8ToLatin1Usage);

    private static VerbEntry Entry(string name, string functionName, string usage) => new(name, usage, (arguments, verbIndex) =>
    {
        VerbArgumentCursor cursor = new(name, arguments, verbIndex);
        return VerbFlagLoop.Run(cursor, false, NoFlags, usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(surroundings.FindFunction(functionName, 1)));
    });

    private static FieldValueTransformer Construct(VerbBuiltInFunction convert) =>
        new(_ => true, value => value.Kind == MillerValueKind.String ? convert(value) : value);
}
