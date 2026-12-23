namespace Snip.Miller.Verbs.Sampling;

/// <summary>mlr 6.24.0's <c>bootstrap</c>: its flag, its usage and its catalogue entry (<c>pkg/transformers/bootstrap.go</c>).</summary>
internal static class BootstrapVerb
{
    private const string Name = "bootstrap";

    private const string Usage =
        "Usage: mlr bootstrap [options]\n" +
        "Emits an n-sample, with replacement, of the input records.\n" +
        "See also mlr sample and mlr shuffle.\n" +
        "Options:\n" +
        "-n {n}    Number of samples to output. Defaults to number of input records. Must\n" +
        "          be non-negative.\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(value => settings.SampleCount = value),
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => new BootstrapTransformer(settings.SampleCount, surroundings.RandomDraws));
    }

    private sealed class Settings
    {
        public long SampleCount { get; set; } = -1;
    }
}
