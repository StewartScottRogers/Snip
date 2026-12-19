using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>reorder</c> verb (<c>transformers/reorder.go</c>): moves fields to the start or end of a record, or before or after another field.</summary>
public static class ReorderVerb
{
    /// <summary>Gets <c>mlr reorder --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr reorder [options]
        Moves specified names to start of record, or end of record.
        Options:
        -e         Put specified field names at record end: default is to put them at
                   record start.
        -f {a,b,c} Field names to reorder.
        -r {a,b,c} Treat field names as regular expressions. Matched fields are moved to
                   start or end, grouped by the order the regexes are given; within each
                   group, fields keep their record order. Example: -r '^YYY,^XXX' puts
                   all YYY-prefixed fields first, then all XXX-prefixed fields, then the
                   rest.
        -b {x}     Put field names specified with -f before field name specified by {x},
                   if any. If {x} isn't present in a given record, the specified fields
                   will not be moved.
        -a {x}     Put field names specified with -f after field name specified by {x},
                   if any. If {x} isn't present in a given record, the specified fields
                   will not be moved.
        -h|--help  Show this message.

        Examples:
        mlr reorder    -f a,b sends input record "d=4,b=2,a=1,c=3" to "a=1,b=2,d=4,c=3".
        mlr reorder -e -f a,b sends input record "d=4,b=2,a=1,c=3" to "d=4,c=3,a=1,b=2".
        mlr reorder -r '^YYY,^XXX' puts YYY-prefixed fields first, then XXX-prefixed fields, then rest.

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("reorder", Usage, Parse);

    /// <summary>Parses <c>reorder</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>reorder</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        ReorderSettings settings = new();
        while (flags.TryTakeFlag(out string flag))
        {
            ApplyFlag(flags, flag, settings);
        }

        if (settings.FieldNames is null)
        {
            throw flags.Error("-f field names required");
        }

        IReadOnlyList<Regex>? regexes = settings.Regexes ? [.. settings.FieldNames.Select(name => Compile(flags, name))] : null;
        return flags.Parsed(new ReorderTransformer(settings.FieldNames, regexes, settings.PutAfter, settings.CenterFieldName));
    }

    private static void ApplyFlag(VerbArguments flags, string flag, ReorderSettings settings)
    {
        switch (flag)
        {
            case "-f" or "-r":
                settings.FieldNames = flags.TakeList(flag);
                settings.Regexes = flag == "-r";
                break;
            case "-b" or "-a":
                settings.CenterFieldName = flags.TakeString(flag);
                settings.PutAfter = flag == "-a";
                break;
            case "-e":
                settings.PutAfter = true;
                settings.CenterFieldName = string.Empty;
                break;
            default:
                throw flags.NotRecognized(flag);
        }
    }

    private static Regex Compile(VerbArguments flags, string text)
    {
        try
        {
            return MillerRegex.Compile(text);
        }
        catch (ArgumentException)
        {
            throw flags.Error($"cannot compile regex [{text}]");
        }
    }
}
