using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>having-fields</c> verb (<c>transformers/having_fields.go</c>): passes records by their field names.</summary>
public static class HavingFieldsVerb
{
    private static readonly Dictionary<string, HavingFieldsCriterion> Criteria = new(StringComparer.Ordinal)
    {
        ["--at-least"] = HavingFieldsCriterion.AtLeast,
        ["--which-are"] = HavingFieldsCriterion.WhichAre,
        ["--at-most"] = HavingFieldsCriterion.AtMost,
        ["--all-matching"] = HavingFieldsCriterion.AllMatching,
        ["--any-matching"] = HavingFieldsCriterion.AnyMatching,
        ["--none-matching"] = HavingFieldsCriterion.NoneMatching,
    };

    /// <summary>Gets <c>mlr having-fields --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr having-fields [options]
        Conditionally passes through records depending on each record's field names.
        Options:
        --at-least {comma-separated names}   Pass records that have at least these field
                                             names.
        --which-are {comma-separated names}  Pass records whose field names are exactly
                                             these.
        --at-most {comma-separated names}    Pass records that have at most these field
                                             names.
        --all-matching {regular expression}  Pass records where all field names match
                                             the regex.
        --any-matching {regular expression}  Pass records where any field name matches
                                             the regex.
        --none-matching {regular expression} Pass records where no field name matches
                                             the regex.
        -h|--help                            Show this message.
        Examples:
          mlr having-fields --which-are amount,status,owner
          mlr having-fields --any-matching 'sda[0-9]'
          mlr having-fields --any-matching '"sda[0-9]"'
          mlr having-fields --any-matching '"sda[0-9]"i' (this is case-insensitive)

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("having-fields", Usage, Parse);

    /// <summary>Parses <c>having-fields</c>' flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split.</param>
    /// <param name="verbIndex">The index of <c>having-fields</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        HavingFieldsCriterion? criterion = null;
        IReadOnlyList<string>? fieldNames = null;
        string regexText = string.Empty;
        while (flags.TryTakeFlag(out string flag))
        {
            criterion = Criteria.TryGetValue(flag, out HavingFieldsCriterion named) ? named : throw flags.NotRecognized(flag);
            (fieldNames, regexText) = TakeOperand(flags, flag, named);
        }

        if (criterion is not HavingFieldsCriterion given)
        {
            throw flags.Error("-a, -b, -n, or --any-matching/--all-matching/--none-matching is required");
        }

        return flags.Parsed(Build(flags, given, fieldNames, regexText));
    }

    private static HavingFieldsTransformer Build(VerbArguments flags, HavingFieldsCriterion criterion, IReadOnlyList<string>? fieldNames, string regexText)
    {
        if (fieldNames is not null)
        {
            return new HavingFieldsTransformer(criterion, fieldNames, null);
        }

        return regexText.Length == 0
            ? throw flags.Error("field names or regex required")
            : new HavingFieldsTransformer(criterion, [], Compile(flags, regexText));
    }

    /// <summary>Takes the flag's value: names for the name tests, a regex for the others.</summary>
    private static (IReadOnlyList<string>? FieldNames, string RegexText) TakeOperand(VerbArguments flags, string flag, HavingFieldsCriterion criterion) =>
        criterion <= HavingFieldsCriterion.AtMost ? (flags.TakeList(flag), string.Empty) : (null, flags.TakeString(flag));

    private static Regex Compile(VerbArguments flags, string text)
    {
        try
        {
            return MillerRegex.Compile(text);
        }
        catch (ArgumentException)
        {
            throw flags.Error($"cannot compile regex \"{text}\"");
        }
    }
}
