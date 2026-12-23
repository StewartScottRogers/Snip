namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>group-by</c>: its argument, its usage and its catalogue entry (<c>pkg/transformers/group_by.go</c>).</summary>
internal static class GroupByVerb
{
    private const string Name = "group-by";

    private const string Usage =
        "Usage: mlr group-by [options] {comma-separated field names}\n" +
        "Outputs records in batches having identical values at specified field names.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        return FlaglessVerb.ReadFlags(cursor, Usage) ?? ParseFieldNames(cursor);
    }

    private static VerbParseResult ParseFieldNames(VerbArgumentCursor cursor)
    {
        if (cursor.AtEnd)
        {
            return cursor.Error("group-by field names required");
        }

        IReadOnlyList<string> fieldNames = VerbArgumentCursor.SplitNames(cursor.Current);
        cursor.Advance();
        return VerbParseResult.Parsed(cursor.Index, surroundings =>
        {
            RecordTexts texts = new(surroundings);
            return new GroupingTransformer(record => texts.JoinSelected(record, fieldNames));
        });
    }
}
