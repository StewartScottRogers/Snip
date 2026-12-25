using System.Text.RegularExpressions;
using Snip.Miller.Verbs.Reshape;

namespace Snip.Miller.Verbs.Fields;

/// <summary>mlr 6.24.0's <c>sort-within-records</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/sort_within_records.go</c>).</summary>
internal static class SortWithinRecordsVerb
{
    private const string Name = "sort-within-records";

    private const string Usage =
        "Usage: mlr sort-within-records [options]\n" +
        "Outputs records sorted lexically ascending by keys.\n" +
        "Options:\n" +
        "-f {names} Sort only these keys; others preserve record order.\n" +
        "-r {regex} Sort only keys matching this regex; others preserve record order.\n" +
        "           Example: -r '^[xy]' sorts keys starting with x or y. With no regex\n" +
        "           argument, -r recursively sorts subobjects/submaps (e.g. for JSON\n" +
        "           input), or combines with -f to treat names as regexes.\n" +
        "-n         Sort field names naturally (e.g. 2 before 12). Combines with -f/-r.\n" +
        "-h|--help  Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<Settings>> Flags = new(StringComparer.Ordinal)
    {
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.Names = names),
        ["-r"] = TakeRegexOrRecursion,
        ["-n"] = (settings, _, _) =>
        {
            settings.IsNatural = true;
            return null;
        },
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        Settings settings = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, settings, Flags, Usage);
        if (stop is not null)
        {
            return stop;
        }

        // With -f '' -r Go reads the first of no names.
        return settings is { HasRegexFlag: true, Names.Count: 0 }
            ? VerbParseResult.ReadPastTheEnd(0)
            : VerbParseResult.Parsed(cursor.Index, _ => Construct(settings));
    }

    /// <summary>Takes <c>-r</c> and the regex after it, unless what follows is a flag or the end of the verb.</summary>
    private static VerbParseResult? TakeRegexOrRecursion(Settings settings, string flag, VerbArgumentCursor cursor)
    {
        settings.HasRegexFlag = true;
        if (cursor.AtEnd || cursor.Current.StartsWith('-') || cursor.Current is "then" or "+")
        {
            return null;
        }

        return cursor.TakeText(flag, pattern => settings.Names = [pattern]);
    }

    private static IRecordTransformer Construct(Settings settings)
    {
        Action<string[]> sortNames = settings.IsNatural
            ? names => GoStableSort.Sort(names, NaturalOrder.Precedes)
            : names => Array.Sort(names, MillerTextEncoding.CompareBytes);
        return settings.Names is null
            ? new SortWithinRecordsTransformer(sortNames, settings.HasRegexFlag)
            : new SortSelectedFieldsTransformer(sortNames, Selector(settings.Names, settings.HasRegexFlag));
    }

    private static Func<string, bool> Selector(IReadOnlyList<string> names, bool areRegexes)
    {
        if (!areRegexes)
        {
            return names.ToHashSet(StringComparer.Ordinal).Contains;
        }

        if (names.Count > 1)
        {
            throw new VerbStoppedException($"mlr {Name}: regex mode takes a single pattern; got {names.Count} names: {string.Join(',', names)}. Use alternation in the regex (e.g. 'a|b') instead of a comma-list.\n");
        }

        Regex regex = MillerRegex.Compile(Name, names[0]);
        return regex.IsMatch;
    }

    private sealed class Settings
    {
        /// <summary>Gets or sets the names <c>-f</c> gave, or the one regex <c>-r</c> gave.</summary>
        public IReadOnlyList<string>? Names { get; set; }

        /// <summary>Gets or sets a value indicating whether <c>-r</c> was given: with <see cref="Names"/> they are a regex, without them maps in the record are sorted too.</summary>
        public bool HasRegexFlag { get; set; }

        public bool IsNatural { get; set; }
    }
}
