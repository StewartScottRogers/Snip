namespace Snip.Miller.Verbs.Records;

/// <summary>mlr 6.24.0's <c>decimate</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/decimate.go</c>).</summary>
internal static class DecimateVerb
{
    private const string Name = "decimate";

    private const string Usage =
        "Usage: mlr decimate [options]\n" +
        "Passes through one of every n records, optionally by category.\n" +
        "Options:\n" +
        "-b         Decimate by printing first of every n.\n" +
        "-e         Decimate by printing last of every n (default).\n" +
        "-g {a,b,c} Optional group-by-field names for decimate counts, e.g. a,b,c.\n" +
        "-n {n}     Decimation factor (default 10).\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-b"] = (settings, _, _) => Set(() => settings.First = true),
        ["-e"] = (settings, _, _) => Set(() => settings.Last = true),
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(factor => settings.Factor = factor) ?? RefuseUnlessPositive(settings.Factor, cursor),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings =>
            {
                RecordTexts texts = new(surroundings);
                return new DecimateTransformer(settings.Factor, settings.KeptRemainder, record => texts.JoinSelected(record, settings.GroupByFieldNames));
            });
    }

    private static VerbParseResult? Set(Action set)
    {
        set();
        return null;
    }

    private static VerbParseResult? RefuseUnlessPositive(long factor, VerbArgumentCursor cursor) =>
        factor > 0 ? null : cursor.Error("-n must be positive");

    private sealed class Settings
    {
        public bool First { get; set; }

        public bool Last { get; set; }

        public long Factor { get; set; } = 10;

        public IReadOnlyList<string> GroupByFieldNames { get; set; } = [];

        /// <summary>Gets which record of each batch passes, from 0: <c>-e</c> wins over <c>-b</c> in any order.</summary>
        public long KeptRemainder => this.First && !this.Last ? 0 : this.Factor - 1;
    }
}
