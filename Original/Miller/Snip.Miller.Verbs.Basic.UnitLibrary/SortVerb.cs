using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Miller's <c>sort</c> verb (<c>transformers/sort.go</c>): sorts records by fields, lexically, case-folded, numerically or naturally.</summary>
public static class SortVerb
{
    private static readonly Comparison<MillerValue> LexicalAscending = ValueComparers.LexicalAscending;
    private static readonly Comparison<MillerValue> LexicalDescending = ValueComparers.LexicalDescending;
    private static readonly Comparison<MillerValue> CaseFoldAscending = ValueComparers.CaseFoldAscending;
    private static readonly Comparison<MillerValue> CaseFoldDescending = ValueComparers.CaseFoldDescending;
    private static readonly Comparison<MillerValue> NumericAscending = ValueComparers.NumericAscending;
    private static readonly Comparison<MillerValue> NumericDescending = ValueComparers.NumericDescending;
    private static readonly Comparison<MillerValue> NaturalAscending = ValueComparers.NaturalAscending;
    private static readonly Comparison<MillerValue> NaturalDescending = ValueComparers.NaturalDescending;

    private static readonly Dictionary<string, Comparison<MillerValue>> PlainKeyFlags = new(StringComparer.Ordinal)
    {
        ["-f"] = LexicalAscending,
        ["-nf"] = NumericAscending,
        ["-nr"] = NumericDescending,
    };

    /// <summary>Gets <c>mlr sort --help</c>'s text, measured from mlr 6.24.0.</summary>
    public static string Usage { get; } = """
        Usage: mlr sort {flags}
        Sorts records primarily by the first specified field, secondarily by the second
        field, and so on.  (Any records not having all specified sort keys will appear
        at the end of the output, in the order they were encountered, regardless of the
        specified sort order.) The sort is stable: records that compare equal will sort
        in the order they were encountered in the input record stream.

        Options:
        -f {a,b,c}      Lexical ascending sort on the specified field names.
        -r {a,b,c}      Lexical descending sort on the specified field names.
        -c {a,b,c}      Case-folded lexical ascending sort on the specified field names.
        -cr {a,b,c}     Case-folded lexical descending sort on the specified field
                        names.
        -n {a,b,c}      Numerical ascending sort on the specified field names; nulls
                        sort last.
        -nf {a,b,c}     Same as -n.
        -nr {a,b,c}     Numerical descending sort on the specified field names; nulls
                        sort first.
        -t {a,b,c}      Natural ascending sort on the specified field names.
        -b              Move sort fields to start of record, as in reorder -b.
        -tr|-rt {a,b,c} Natural descending sort on the specified field names.
        -h|--help       Show this message.

        Example:
          mlr sort -f a,b -nr x,y,z
        which is the same as:
          mlr sort -f a -f b -nr x -nr y -nr z

        """.ReplaceLineEndings("\n");

    /// <summary>Gets the verb's registration entry.</summary>
    public static BasicVerb Verb { get; } = new("sort", Usage, Parse);

    /// <summary>Parses <c>sort</c>'s flags.</summary>
    /// <param name="arguments">The command line after the program name, bundled flags split (so <c>-nr</c> arrives as <c>-n -r</c>).</param>
    /// <param name="verbIndex">The index of <c>sort</c> in <paramref name="arguments"/>.</param>
    /// <returns>The transformer and where the flags end, or the help or error.</returns>
    public static VerbParse Parse(IReadOnlyList<string> arguments, int verbIndex) =>
        VerbArguments.Run(arguments, verbIndex, Usage, ParseFlags);

    private static VerbParse ParseFlags(VerbArguments flags)
    {
        List<string> fieldNames = [];
        List<Comparison<MillerValue>> comparers = [];
        bool moveToHead = false;
        while (flags.TryTakeFlag(out string flag))
        {
            if (flag == "-b")
            {
                moveToHead = true;
                continue;
            }

            (string listFlag, Comparison<MillerValue> comparer) = KeyFlag(flags, flag);
            foreach (string name in flags.TakeList(listFlag))
            {
                fieldNames.Add(name);
                comparers.Add(comparer);
            }
        }

        if (fieldNames.Count == 0)
        {
            throw flags.Error("-f sort fields required");
        }

        return flags.Parsed(new SortTransformer(fieldNames, comparers, moveToHead));
    }

    /// <summary>Reads a sort-key flag, and the <c>-r</c>, <c>-t</c> or <c>-f</c> after it that Miller pairs with it, as upstream's switch does.</summary>
    private static (string ListFlag, Comparison<MillerValue> Comparer) KeyFlag(VerbArguments flags, string flag)
    {
        if (PlainKeyFlags.TryGetValue(flag, out Comparison<MillerValue>? plain))
        {
            return (flag, plain);
        }

        return flag switch
        {
            "-c" => flags.PeekUnchecked() == "-r" ? Paired(flags, "-nr", CaseFoldDescending) : (flag, CaseFoldAscending),
            "-t" => PairedIfNext(flags, flag, "-r", NaturalDescending),
            "-r" => PairedIfNext(flags, flag, "-t", LexicalDescending),
            "-n" => NumericFlag(flags),
            _ => throw flags.NotRecognized(flag),
        };
    }

    private static (string ListFlag, Comparison<MillerValue> Comparer) NumericFlag(VerbArguments flags)
    {
        flags.RequireValue("-n");
        string next = flags.PeekUnchecked();
        if (next == "-f")
        {
            return Paired(flags, "-nf", NumericAscending);
        }

        return next == "-r" ? Paired(flags, "-nr", NumericDescending) : ("-n", NumericAscending);
    }

    /// <summary>For <c>-t</c> and <c>-r</c>: checks there is a value, and when it is <paramref name="partner"/> takes the pair as <c>-tr</c>, natural order.</summary>
    private static (string ListFlag, Comparison<MillerValue> Comparer) PairedIfNext(VerbArguments flags, string flag, string partner, Comparison<MillerValue> alone)
    {
        flags.RequireValue(flag);
        return flags.PeekUnchecked() == partner ? Paired(flags, "-tr", NaturalAscending) : (flag, alone);
    }

    private static (string ListFlag, Comparison<MillerValue> Comparer) Paired(VerbArguments flags, string listFlag, Comparison<MillerValue> comparer)
    {
        flags.Skip();
        return (listFlag, comparer);
    }
}
