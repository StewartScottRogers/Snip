using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Flatten;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>mlr 6.24.0's <c>unflatten</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/unflatten.go</c>).</summary>
internal static class UnflattenVerb
{
    private const string Name = "unflatten";

    private const string Usage =
        "Usage: mlr unflatten [options]\n" +
        "Reverses flatten. Example: field with name 'a.b.c' and value 4\n" +
        "becomes name 'a' and value '{\"b\": { \"c\": 4 }}'.\n" +
        "Options:\n" +
        "-f {a,b,c}  Comma-separated list of field names to unflatten (default all).\n" +
        "-s {string} Separator, defaulting to mlr --flatsep value.\n" +
        "-h|--help   Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        FlattenSettings settings = new();
        return VerbFlagLoop.Run(cursor, settings, FlattenSettings.Flags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings));
    }

    private static RecordMappingTransformer Construct(FlattenSettings settings, VerbSurroundings surroundings)
    {
        RecordUnflattener unflattener = new(settings.SeparatorOr(surroundings.FlattenSeparator), surroundings.StandardError, surroundings.WarnedUnflattenNames);
        IReadOnlySet<string>? names = settings.FieldNames;
        return new RecordMappingTransformer(names is null ? unflattener.Unflatten : record => UnflattenNamed(unflattener, record, names));
    }

    private static MillerMap UnflattenNamed(RecordUnflattener unflattener, MillerMap record, IReadOnlySet<string> names)
    {
        try
        {
            return unflattener.UnflattenNamed(record, names);
        }
        catch (MillerFormatException exception)
        {
            throw new VerbStoppedException(exception.Message + "\n", exception);
        }
    }
}
